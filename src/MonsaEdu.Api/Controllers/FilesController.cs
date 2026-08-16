using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Infrastructure.Files;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FilesController : ControllerBase
{
    // كل غرض رفع له حد أقصى لحجم الملف وامتدادات مسموح بيها صراحةً (Allowlist).
    // معتمدين على الامتداد + التحقق الفعلي من محتوى الملف (Magic Bytes) مش على الـContent-Type
    // اللي بيبعته المتصفح لوحده، لأنه قابل للتزوير بسهولة ومش دليل كافي على نوع الملف الحقيقي.
    private static readonly Dictionary<string, (long MaxBytes, string[] AllowedExtensions)> PurposeLimits = new()
    {
        ["course-cover"] = (5 * 1024 * 1024, new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" }),
        ["profile-image"] = (5 * 1024 * 1024, new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" }),
        ["lesson-video"] = (2L * 1024 * 1024 * 1024, new[] { ".mp4", ".mov", ".m4v", ".webm" }),
        ["lesson-file"] = (20 * 1024 * 1024, new[] { ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx", ".jpg", ".jpeg", ".png", ".webp" }),
        ["assignment-submission"] = (20 * 1024 * 1024, new[] { ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx", ".jpg", ".jpeg", ".png", ".webp", ".zip" }),
        // إجابة سؤال امتحان من نوع "رفع صورة" (QuestionType.ImageUpload) - صور بس (زي غلاف
        // المادة/صورة البروفايل)، مفيش داعي لملفات تانية هنا. راجع ExamTakingPage.tsx بالفرونت اند.
        ["exam-answer"] = (5 * 1024 * 1024, new[] { ".jpg", ".jpeg", ".png", ".webp" }),
    };

    // الأغراض اللي دايمًا صورة (مفيش مستندات/فيديوهات) - دي بس اللي بنعدّي عليها خطوة التصغير.
    // "lesson-file" مستبعد عمدًا لأنه بيقبل صور ومستندات مع بعض (PDF/Word/Excel)، والتصغير
    // مبيعملش حاجة لغير الصور أصلًا فمفيش ضرر لو ضفناه، لكن سيبناه زي ما هو حاليًا تبسيطًا للنطاق.
    private static readonly HashSet<string> ImagePurposes = new(StringComparer.OrdinalIgnoreCase)
    {
        "course-cover", "profile-image", "exam-answer",
    };

    // أقصى بعد (عرض أو ارتفاع) بعد التصغير - 1600 بكسل كفاية جدًا حتى لو الصورة اتعرضت full-width
    // على شاشة عريضة، وأصغر بكتير من الصور اللي بترفع مباشرة من كاميرا موبايل (غالبًا 3000+ بكسل)
    private const int MaxImageDimension = 1600;
    private const int JpegQuality = 78;

    private readonly IFileStorageService _storage;
    private readonly IImageProcessingService _imageProcessing;

    public FilesController(IFileStorageService storage, IImageProcessingService imageProcessing)
    {
        _storage = storage;
        _imageProcessing = imageProcessing;
    }

    public record UploadFileResult(string Url);

    [HttpPost("upload")]
    [Authorize]
    [RequestSizeLimit(2_100_000_000)]
    public async Task<ActionResult<UploadFileResult>> Upload([FromForm] string purpose, IFormFile file)
    {
        if (!PurposeLimits.TryGetValue(purpose, out var limits))
            return BadRequest("نوع الرفع غير معروف.");

        if (file is null || file.Length == 0)
            return BadRequest("لم يتم اختيار ملف.");

        if (file.Length > limits.MaxBytes)
            return BadRequest($"حجم الملف أكبر من الحد المسموح ({limits.MaxBytes / (1024 * 1024)} ميجابايت).");

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(extension) || !limits.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            return BadRequest("نوع الملف غير مسموح لهذا الاستخدام.");

        // نقرأ أول بايتات من الملف الفعلي ونتأكد إنها بتطابق توقيع الامتداد المُعلن،
        // عشان نمنع رفع ملف تنفيذي (زي HTML/JS) بامتداد مزوّر شكله صورة أو مستند
        var header = new byte[FileSignatureValidator.RequiredHeaderBytes];
        var totalRead = 0;
        await using (var headerStream = file.OpenReadStream())
        {
            // Stream.ReadAsync مش مضمون يملأ الـbuffer بالكامل من أول نداء واحد حتى لو فيه بيانات كفاية،
            // فلازم نكرر القراءة لحد ما نوصل للحجم المطلوب أو نخلّص الملف (EOF)
            while (totalRead < header.Length)
            {
                var read = await headerStream.ReadAsync(header.AsMemory(totalRead, header.Length - totalRead));
                if (read == 0) break;
                totalRead += read;
            }
        }

        if (totalRead < header.Length)
            Array.Resize(ref header, totalRead);

        if (!FileSignatureValidator.MatchesSignature(extension, header))
            return BadRequest("محتوى الملف لا يطابق نوعه المُعلن. تأكد إنك بترفع ملف سليم من النوع المسموح.");

        await using var stream = file.OpenReadStream();
        var contentType = file.ContentType;
        Stream uploadStream = stream;
        MemoryStream? resizedStream = null;

        // تصغير الصورة قبل التخزين لأغراض صور الكارت/البروفايل (راجع ImageProcessingService) -
        // بيمنع تخزين وتحميل صور بأبعاد أصلية ضخمة في أماكن العرض الصغيرة (كارت كورس، صورة بروفايل)
        if (ImagePurposes.Contains(purpose))
        {
            var processed = await _imageProcessing.ResizeIfImageAsync(stream, contentType, MaxImageDimension, JpegQuality);
            resizedStream = processed.Content as MemoryStream;
            uploadStream = processed.Content;
            contentType = processed.ContentType;
        }

        try
        {
            var url = await _storage.UploadAsync(uploadStream, file.FileName, contentType, purpose);
            return Ok(new UploadFileResult(url));
        }
        finally
        {
            if (resizedStream is not null)
                await resizedStream.DisposeAsync();
        }
    }
}
