using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Jobs;

// تحويل فيديو درس لصيغة HLS متعددة الجودات في الخلفية (بند 4 في وثيقة المتطلبات - البث
// التكيفي) - بتتجدول فورًا (Fire-and-forget، مش دورية) لما مدرس يرفع/يغيّر فيديو درس
// (راجع CreateLessonCommand/UpdateLessonCommand و IBackgroundJobScheduler).
//
// كلاس Hangfire-agnostic بالكامل زي باقي كلاسات Jobs (راجع الكومنت في ExpireSubscriptionsJob) -
// الجدولة الفعلية بتتم عن طريق HangfireBackgroundJobScheduler في طبقة Infrastructure.
//
// لو الدرس اتحذف أو الفيديو اتغيّر تاني قبل ما المهمة تخلص، أو ffmpeg مش متاح على السيرفر،
// أو أي فشل تاني - المهمة بترجع بهدوء من غير Exception، ورابط الفيديو الخام يفضل شغال عادي
// (Progressive Download) بدل الـ HLS. الطالب مبيلاحظش أي انقطاع، بس مبيستفدش من الجودة التكيفية.
public class TranscodeLessonVideoJob
{
    private readonly IApplicationDbContext _db;
    private readonly IVideoTranscodingService _transcodingService;

    public TranscodeLessonVideoJob(IApplicationDbContext db, IVideoTranscodingService transcodingService)
    {
        _db = db;
        _transcodingService = transcodingService;
    }

    public async Task ExecuteAsync(int lessonId, CancellationToken cancellationToken = default)
    {
        if (!_transcodingService.IsEnabled)
            return;

        var lesson = await _db.Lessons.FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (lesson is null || string.IsNullOrWhiteSpace(lesson.VideoUrl))
            return;

        // لو الرابط أصلًا HLS (يعني اتحوّل قبل كده، أو المدرس لصق رابط m3u8 جاهز) أو مش ملف فيديو
        // خام من عندنا (رابط يوتيوب/فيميو مضمّن مثلًا) - مفيش داعي/معنى نحاول نحوّله
        if (!LooksLikeOwnRawVideoFile(lesson.VideoUrl))
            return;

        var sourceUrl = lesson.VideoUrl;
        var masterPlaylistUrl = await _transcodingService.TranscodeToAdaptiveHlsAsync(
            sourceUrl, storageFolder: $"hls/lesson-{lessonId}", cancellationToken);

        if (masterPlaylistUrl is null)
            return;

        // بنعيد نجيب الدرس تاني (مش نعتمد على الـ Instance القديم) عشان لو المدرس غيّر الفيديو
        // خلال وقت التحويل (اللي ممكن ياخد دقايق)، منكتبش فوق الفيديو الجديد برابط HLS للقديم
        var freshLesson = await _db.Lessons.FirstOrDefaultAsync(l => l.Id == lessonId, cancellationToken);
        if (freshLesson is null || freshLesson.VideoUrl != sourceUrl)
            return;

        freshLesson.VideoUrl = masterPlaylistUrl;
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static bool LooksLikeOwnRawVideoFile(string url)
    {
        if (url.Contains("youtube.com", StringComparison.OrdinalIgnoreCase) ||
            url.Contains("youtu.be", StringComparison.OrdinalIgnoreCase) ||
            url.Contains("vimeo.com", StringComparison.OrdinalIgnoreCase))
            return false;

        string[] rawVideoExtensions = [".mp4", ".mov", ".mkv", ".webm", ".avi", ".m4v"];
        var withoutQuery = url.Split('?')[0];
        return rawVideoExtensions.Any(ext => withoutQuery.EndsWith(ext, StringComparison.OrdinalIgnoreCase));
    }
}
