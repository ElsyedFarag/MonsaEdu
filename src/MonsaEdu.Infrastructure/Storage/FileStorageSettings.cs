namespace MonsaEdu.Infrastructure.Storage;

// إعدادات تخزين الملفات - بتتقرأ من قسم "FileStorage" في appsettings.json
public class FileStorageSettings
{
    // "Local" (افتراضي، يشتغل من غير أي إعدادات) أو "S3" (لتفعيل التخزين السحابي الحقيقي)
    public string Provider { get; set; } = "Local";

    public LocalStorageSettings Local { get; set; } = new();
    public S3StorageSettings S3 { get; set; } = new();
}

public class LocalStorageSettings
{
    // المسار على القرص جوه wwwroot اللي بيتخزن فيه الملفات المرفوعة
    public string BasePath { get; set; } = "uploads";

    // لو فاضي، بيتحسب تلقائيًا من الطلب الحالي (scheme+host) - محتاجه بس لو السيرفر وراء بروكسي بيغيّر الدومين الظاهر للمستخدم
    public string? PublicBaseUrl { get; set; }
}

// يشتغل مع Amazon S3 وأي خدمة متوافقة معاه بنفس الـ API (Cloudflare R2, DigitalOcean Spaces, MinIO للتجربة المحلية)
// عن طريق تحديد ServiceUrl مخصص بدل رابط AWS الافتراضي
public class S3StorageSettings
{
    public string BucketName { get; set; } = "";
    public string Region { get; set; } = "us-east-1";
    public string AccessKeyId { get; set; } = "";
    public string SecretAccessKey { get; set; } = "";

    // اتركه فاضي لـ Amazon S3 الرسمي؛ حط رابط الخدمة المتوافقة (زي R2/Spaces/MinIO) هنا لو مستخدمها بدل AWS
    public string? ServiceUrl { get; set; }

    // الرابط العام اللي هيتحط في قاعدة البيانات (زي رابط CloudFront لو موجود قدام الـ Bucket). لو فاضي بيتحسب من ServiceUrl/AWS تلقائيًا
    public string? PublicBaseUrl { get; set; }
}
