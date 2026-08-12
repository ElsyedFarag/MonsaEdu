namespace MonsaEdu.Application.Common.Interfaces;

// طبقة تجريد لتخزين الملفات - بديل حقيقي لنمط "الصق رابط" المستخدم سابقًا لصور الغلاف والفيديوهات والمرفقات.
// التنفيذ الفعلي ممكن يكون تخزين محلي على القرص (الافتراضي، يشتغل من غير أي إعدادات) أو S3/متوافق معه
// (Amazon S3, Cloudflare R2, DigitalOcean Spaces...) لما تتحط بيانات اعتماد حقيقية
public interface IFileStorageService
{
    // بيرفع الملف ويرجع الرابط العام النهائي بتاعه اللي يتخزن في قاعدة البيانات (CoverImageUrl, VideoUrl, FileUrl...)
    Task<string> UploadAsync(Stream content, string fileName, string contentType, string folder, CancellationToken cancellationToken = default);

    // بيحذف ملف مرفوع سابقًا بمعرفة رابطه العام - مفيد لما نستبدل صورة غلاف أو نحذف مرفق قديم
    Task DeleteAsync(string fileUrl, CancellationToken cancellationToken = default);
}
