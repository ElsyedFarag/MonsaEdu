using MonsaEdu.Application.Common.Interfaces;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace MonsaEdu.Infrastructure.Files;

// راجع IImageProcessingService للشرح الكامل لسبب وجود الخطوة دي. التنفيذ هنا بيستخدم
// SixLabors.ImageSharp (مكتبة .NET خالصة، من غير أي اعتماد على أدوات نظام تشغيل خارجية
// زي libvips/ImageMagick، فشغّالة على أي بيئة استضافة زي QuestPDF بالظبط).
public class ImageProcessingService : IImageProcessingService
{
    // أنواع الصور المعروفة اللي بنعالجها فعليًا - أي حاجة تانية (أو صورة GIF متحركة، اللي
    // ImageSharp بيحمّلها كتردات متعددة وممكن يفقد الحركة لو اتحفظت بصيغة تانية) بترجع زي ما هي
    private static readonly HashSet<string> SupportedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/png", "image/webp",
    };

    public async Task<ProcessedImage> ResizeIfImageAsync(
        Stream content, string contentType, int maxDimension, int quality, CancellationToken cancellationToken = default)
    {
        if (!SupportedContentTypes.Contains(contentType))
            return new ProcessedImage(content, contentType, string.Empty);

        // بنقرأ المحتوى كله في الذاكرة الأول (بدل ما نمرر الـ Stream الأصلي مباشرة لـ ImageSharp)
        // عشان لو فشل الـ decode لأي سبب (ملف تالف، صورة بصيغة داخلية مش مدعومة فعليًا رغم
        // الامتداد) نقدر نرجّع لنفس المحتوى الأصلي من الأول من غير ما نكون استهلكنا الـ Stream
        var original = new MemoryStream();
        await content.CopyToAsync(original, cancellationToken);
        original.Position = 0;

        try
        {
            using var image = await Image.LoadAsync(original, cancellationToken);

            // لو الصورة أصلًا أصغر من أو تساوي الحد الأقصى، مفيش داعي نعمل upscale أو حتى
            // نعيد ترميزها (ده كان ممكن يكبّر حجم صورة WebP مضغوطة كويس أصلًا بلا داعي)
            if (image.Width <= maxDimension && image.Height <= maxDimension)
            {
                original.Position = 0;
                return new ProcessedImage(original, contentType, string.Empty);
            }

            image.Mutate(ctx => ctx.Resize(new ResizeOptions
            {
                Mode = ResizeMode.Max, // بيحافظ على النسبة الأصلية للصورة، الحد الأقصى للعرض/الارتفاع بس
                Size = new Size(maxDimension, maxDimension),
            }));

            var output = new MemoryStream();
            IImageEncoder encoder = contentType.ToLowerInvariant() switch
            {
                "image/png" => new PngEncoder(),
                "image/webp" => new WebpEncoder { Quality = quality },
                _ => new JpegEncoder { Quality = quality },
            };
            await image.SaveAsync(output, encoder, cancellationToken);
            output.Position = 0;

            await original.DisposeAsync();
            return new ProcessedImage(output, contentType, string.Empty);
        }
        catch
        {
            // أي فشل غير متوقع في المعالجة (صيغة داخلية غريبة، ملف شبه تالف نجح من فحص التوقيع
            // بس فشل مع ImageSharp) - نرجّع الملف الأصلي زي ما هو بدل ما نوقف عملية الرفع كلها،
            // لأن التصغير تحسين أداء مش شرط لصحة العملية
            original.Position = 0;
            return new ProcessedImage(original, contentType, string.Empty);
        }
    }
}
