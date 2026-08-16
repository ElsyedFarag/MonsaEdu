namespace MonsaEdu.Application.Common.Interfaces;

// بيدّي طبقة تجريد لتصغير/ضغط الصور قبل تخزينها (راجع ImageProcessingService في Infrastructure
// للتنفيذ الفعلي بـ ImageSharp). الهدف: صور الغلاف/البروفايل بتترفع أحيانًا بأبعاد أصلية ضخمة
// (كاميرا موبايل بترفع 3000×4000 بكسل مثلًا) بينما بتتعرض في الفرونت إند في مساحة صغيرة
// (كارت كورس بارتفاع ~144px) - رفع الصورة زي ما هي معناها المتصفح بيحمّل ويفكّ تشفير صورة
// أضعاف المساحة المعروضة بكذا مرة، وده اللي كان بيسبب تقطيع/بطء ملحوظ في صفحة الكورسات.
public interface IImageProcessingService
{
    // بيرجع Stream جديد بعد التصغير (لو الصورة أصلًا أصغر من الحد الأقصى، أو مش صورة معروفة
    // النوع، بيرجع نفس المحتوى الأصلي من غير تعديل) + الـ Content-Type النهائي بعد المعالجة.
    // maxDimension: أقصى عرض/ارتفاع للصورة الناتجة (بالنسبة الأصلية محفوظة، Fit = Max).
    Task<ProcessedImage> ResizeIfImageAsync(
        Stream content, string contentType, int maxDimension, int quality, CancellationToken cancellationToken = default);
}

public record ProcessedImage(Stream Content, string ContentType, string FileNameSuffix);
