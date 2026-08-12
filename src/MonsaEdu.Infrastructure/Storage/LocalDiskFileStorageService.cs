using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Infrastructure.Storage;

// تخزين الملفات على قرص السيرفر نفسه، جوه wwwroot، وبتتقدّم عن طريق UseStaticFiles.
// ده الافتراضي: يشتغل فورًا من غير أي إعدادات إضافية، مناسب للتطوير أو لسيرفر واحد بسيط.
// لبيئة إنتاج بمقياس أكبر أو عدة سيرفرات خلف Load Balancer، استخدم مزوّد S3 بدل كده (القسم التاني في appsettings.json)
public class LocalDiskFileStorageService : IFileStorageService
{
    private readonly FileStorageSettings _settings;
    private readonly IWebHostEnvironment _env;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public LocalDiskFileStorageService(
        IOptions<FileStorageSettings> settings, IWebHostEnvironment env, IHttpContextAccessor httpContextAccessor)
    {
        _settings = settings.Value;
        _env = env;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<string> UploadAsync(Stream content, string fileName, string contentType, string folder, CancellationToken cancellationToken = default)
    {
        var safeFolder = SanitizeSegment(folder);
        var safeFileName = $"{Guid.NewGuid():N}-{SanitizeSegment(Path.GetFileName(fileName))}";

        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var targetDirectory = Path.Combine(webRoot, _settings.Local.BasePath, safeFolder);
        Directory.CreateDirectory(targetDirectory);

        var fullPath = Path.Combine(targetDirectory, safeFileName);
        await using (var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write))
        {
            await content.CopyToAsync(fileStream, cancellationToken);
        }

        var relativeUrl = $"/{_settings.Local.BasePath}/{safeFolder}/{safeFileName}".Replace("\\", "/");
        // مهم: بنستخدم IsNullOrWhiteSpace مش ?? لأن القيمة الافتراضية في appsettings.json
        // هي "" (نص فاضي) مش null، و ?? بيعتبر "" قيمة صالحة فمكنش بيرجع لـ GetRequestBaseUrl() خالص
        var baseUrl = string.IsNullOrWhiteSpace(_settings.Local.PublicBaseUrl)
            ? GetRequestBaseUrl()
            : _settings.Local.PublicBaseUrl.TrimEnd('/');

        return $"{baseUrl}{relativeUrl}";
    }

    public Task DeleteAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        try
        {
            var uri = new Uri(fileUrl, UriKind.RelativeOrAbsolute);
            var path = uri.IsAbsoluteUri ? uri.AbsolutePath : fileUrl;
            var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");

            // بعكس UploadAsync، هنا مفيش SanitizeSegment على كل جزء من المسار (لأن path بيجي كامل
            // من رابط مخزّن، مش من اسم ملف/مجلد منفصلين) - فلازم نتأكد صراحةً إن المسار النهائي
            // بعد الـ Combine ما "هربش" برّه webRoot عن طريق "../" قبل ما نحذف أي حاجة (Path Traversal).
            var combinedPath = Path.Combine(webRoot, path.TrimStart('/').Replace("/", Path.DirectorySeparatorChar.ToString()));
            var fullPath = Path.GetFullPath(combinedPath);
            var normalizedWebRoot = Path.GetFullPath(webRoot);

            if (!fullPath.StartsWith(normalizedWebRoot, StringComparison.OrdinalIgnoreCase))
                return Task.CompletedTask; // المسار طلع برّه مجلد الرفع - نتجاهل بصمت، مش هنحذف حاجة برّه

            if (File.Exists(fullPath))
                File.Delete(fullPath);
        }
        catch
        {
            // حذف الملف مش عملية حرجة - لو فشل (رابط خارجي مش محلي مثلًا) منسيبوش يوقف باقي العملية
        }

        return Task.CompletedTask;
    }

    private string GetRequestBaseUrl()
    {
        var request = _httpContextAccessor.HttpContext?.Request;
        return request is not null ? $"{request.Scheme}://{request.Host}" : "";
    }

    // بيمنع أي محاولة للخروج من مجلد الرفع (Path Traversal) عن طريق ../ أو حروف مش آمنة في اسم الملف/المجلد
    private static string SanitizeSegment(string segment)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var cleaned = new string(segment.Where(c => !invalidChars.Contains(c) && c != '/' && c != '\\').ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "file" : cleaned;
    }
}
