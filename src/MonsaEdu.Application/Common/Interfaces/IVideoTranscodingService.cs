namespace MonsaEdu.Application.Common.Interfaces;

// خدمة تحويل الفيديو لصيغة HLS متعددة الجودات (Adaptive Bitrate) - بند 4 (الأداء) في وثيقة
// المتطلبات غير الوظيفية: "تشغيل سلس للفيديو عبر CDN مع دعم البث التكيفي". بتشتغل في الخلفية
// (راجع TranscodeLessonVideoJob) بعد رفع الفيديو الأصلي مباشرة - الطالب يقدر يشغّل الفيديو
// الخام فورًا (رابط مباشر) للحد ما التحويل يخلص، وبعدين الدرس بيترقّى تلقائيًا لملف HLS
// (m3u8) بيدعم جودات متعددة تتبدّل تلقائيًا حسب سرعة إنترنت الطالب.
//
// بترجع null بهدوء (من غير Exception) في أي حالة فشل - ملف الفيديو الخام يفضل شغال عادي
// (Progressive Download) وده أهم من فشل الميزة كلها. الحالات دي تشمل: ffmpeg مش متثبت على
// السيرفر، الفيديو المصدر مش قابل للتحميل، أو أي فشل في عملية التحويل نفسها
public interface IVideoTranscodingService
{
    bool IsEnabled { get; }

    // sourceVideoUrl: رابط الفيديو الخام (اللي المدرس رفعه بالفعل عن طريق IFileStorageService).
    // storageFolder: المجلد المنطقي اللي هيتخزن فيه ناتج التحويل (segments + playlists)،
    // بنفس فكرة الـ "folder" في IFileStorageService.UploadAsync.
    // بترجع رابط الـ master playlist (master.m3u8) النهائي القابل للتشغيل مباشرة من مشغّل بيدعم HLS
    Task<string?> TranscodeToAdaptiveHlsAsync(string sourceVideoUrl, string storageFolder, CancellationToken cancellationToken = default);
}
