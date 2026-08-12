namespace MonsaEdu.Application.Common.Interfaces;

// عكس IFileStorageService.UploadAsync: بيجيب محتوى ملف اتخزّن قبل كده برابطه العام - مستخدم
// حاليًا بس في ميزات الذكاء الاصطناعي (توليد أسئلة/تلخيص) عشان نبعت ملف PDF مرفق بالدرس للنموذج
// كـ document فعلي بدل ما نحاول نستخرج نصه بأنفسنا (مفيش مكتبة استخراج نص PDF في المشروع أصلًا -
// راجع التعليق في AnthropicEducationalContentAiClient). بيرجع null بهدوء لو الرابط مش قابل للوصول
// أو الملف أكبر من الحد المسموح - مفيش داعي نفشّل الطلب كله عشان مرفق اختياري
public interface IRemoteFileDownloader
{
    Task<DownloadedFile?> DownloadAsync(string fileUrl, CancellationToken cancellationToken = default);
}

public record DownloadedFile(byte[] Bytes, string? ContentType);
