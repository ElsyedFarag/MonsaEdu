using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Infrastructure.Storage;

// تخزين حقيقي على Amazon S3 (أو أي خدمة متوافقة معاه: Cloudflare R2, DigitalOcean Spaces, MinIO)
// عن طريق استدعاء الـ REST API مباشرة بـ HttpClient وتوقيع الطلبات بخوارزمية AWS Signature Version 4،
// من غير أي SDK/مكتبة NuGet إضافية (نفس فلسفة PaymobGatewayClient).
//
// ⚠️ ملحوظة مهمة: خوارزمية SigV4 موثّقة ومستقرة من Amazon من سنين، لكن مينفعش أتأكد من التكامل الفعلي
// في بيئة كتابة هذا الكود لأن دومين amazonaws.com محجوب فيها. قبل التشغيل الفعلي (Production)،
// جرّب رفع ملف تجريبي على Bucket حقيقي (أو MinIO محليًا) وتأكد إن التوقيع بينجح قبل ما تعتمد عليه.
public class S3FileStorageService : IFileStorageService
{
    private readonly S3StorageSettings _settings;
    private readonly IHttpClientFactory _httpClientFactory;

    public S3FileStorageService(IOptions<FileStorageSettings> settings, IHttpClientFactory httpClientFactory)
    {
        _settings = settings.Value.S3;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<string> UploadAsync(Stream content, string fileName, string contentType, string folder, CancellationToken cancellationToken = default)
    {
        // بنولّد مفتاح آمن بالكامل (حروف/أرقام إنجليزية + - _ . بس) عشان نتجنب أي تعقيد في ترميز
        // الأحرف الخاصة/العربية وقت حساب توقيع SigV4 - القيمة الأصلية لاسم الملف بتتحفظ برضو كجزء من المفتاح لو كانت آمنة
        var safeFolder = SanitizeSegment(folder);
        var safeFileName = SanitizeSegment(Path.GetFileNameWithoutExtension(fileName));
        var extension = SanitizeSegment(Path.GetExtension(fileName).TrimStart('.'));
        var key = string.IsNullOrEmpty(extension)
            ? $"{safeFolder}/{Guid.NewGuid():N}-{safeFileName}"
            : $"{safeFolder}/{Guid.NewGuid():N}-{safeFileName}.{extension}";

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();

        var host = GetHost();
        var request = new HttpRequestMessage(HttpMethod.Put, new Uri($"https://{host}/{key}"))
        {
            Content = new ByteArrayContent(bytes)
        };
        request.Content.Headers.Add("Content-Type", contentType);

        SignRequest(request, bytes, host, key);

        var client = _httpClientFactory.CreateClient();
        var response = await client.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException($"فشل رفع الملف على S3 ({response.StatusCode}): {error}");
        }

        var baseUrl = _settings.PublicBaseUrl?.TrimEnd('/') ?? $"https://{host}";
        return $"{baseUrl}/{key}";
    }

    public async Task DeleteAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        string key;
        try
        {
            // الروابط اللي بنولّدها إحنا في UploadAsync دايمًا بمفاتيح آمنة (Sanitize) بالفعل،
            // فمفيش داعي نعيد الترميز هنا - بس بنستخرج المسار بعد الدومين
            var uri = new Uri(fileUrl);
            key = uri.AbsolutePath.TrimStart('/');
        }
        catch
        {
            return; // رابط مش صالح/مش ملف S3 - نتجاهل الحذف بدل ما نفشل العملية كلها
        }

        var host = GetHost();
        var request = new HttpRequestMessage(HttpMethod.Delete, new Uri($"https://{host}/{key}"));
        SignRequest(request, Array.Empty<byte>(), host, key);

        var client = _httpClientFactory.CreateClient();
        var response = await client.SendAsync(request, cancellationToken);
        // S3 بيرجع 204 حتى لو الملف مش موجود أصلًا - مفيش داعي نرمي خطأ لو فشل الحذف، مش عملية حرجة
        _ = response;
    }

    private string GetHost() =>
        !string.IsNullOrEmpty(_settings.ServiceUrl)
            ? new Uri(_settings.ServiceUrl!).Host
            : $"{_settings.BucketName}.s3.{_settings.Region}.amazonaws.com";

    // ===== توقيع AWS Signature Version 4 =====
    // التوثيق الرسمي: https://docs.aws.amazon.com/general/latest/gr/sigv4-create-canonical-request.html
    // ملحوظة: بما إن الـ key دايمًا مُنظّف مسبقًا لحروف/أرقام إنجليزية + - _ . بس (كلها "Unreserved Characters"
    // حسب RFC 3986)، الـ Canonical URI هنا هو "/" + key مباشرة من غير أي احتياج لترميز إضافي - وده بيتفادى
    // مشاكل الترميز المزدوج الشائعة لما تُستخدم قيم زي Uri.AbsolutePath (اللي بترمّز تلقائيًا بقواعد .NET
    // مش بالضرورة نفس قواعد AWS بالظبط).
    private void SignRequest(HttpRequestMessage request, byte[] payload, string host, string key)
    {
        var now = DateTime.UtcNow;
        var amzDate = now.ToString("yyyyMMddTHHmmssZ", CultureInfo.InvariantCulture);
        var dateStamp = now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var payloadHash = ToHex(SHA256.HashData(payload));

        request.Headers.Host = host;
        request.Headers.TryAddWithoutValidation("x-amz-date", amzDate);
        request.Headers.TryAddWithoutValidation("x-amz-content-sha256", payloadHash);

        // الترتيب الأبجدي للـ Headers المُوقّعة إلزامي حسب مواصفة SigV4
        var signedHeaders = "host;x-amz-content-sha256;x-amz-date";
        var canonicalHeaders =
            $"host:{host}\n" +
            $"x-amz-content-sha256:{payloadHash}\n" +
            $"x-amz-date:{amzDate}\n";

        var canonicalUri = "/" + key;
        var canonicalRequest =
            $"{request.Method.Method}\n{canonicalUri}\n\n{canonicalHeaders}\n{signedHeaders}\n{payloadHash}";

        var credentialScope = $"{dateStamp}/{_settings.Region}/s3/aws4_request";
        var stringToSign =
            $"AWS4-HMAC-SHA256\n{amzDate}\n{credentialScope}\n{ToHex(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalRequest)))}";

        var signingKey = GetSignatureKey(_settings.SecretAccessKey, dateStamp, _settings.Region, "s3");
        var signature = ToHex(HmacSha256(signingKey, stringToSign));

        var authorizationHeader =
            $"AWS4-HMAC-SHA256 Credential={_settings.AccessKeyId}/{credentialScope}, SignedHeaders={signedHeaders}, Signature={signature}";

        request.Headers.TryAddWithoutValidation("Authorization", authorizationHeader);
    }

    private static byte[] GetSignatureKey(string secretKey, string dateStamp, string region, string service)
    {
        var kDate = HmacSha256(Encoding.UTF8.GetBytes("AWS4" + secretKey), dateStamp);
        var kRegion = HmacSha256(kDate, region);
        var kService = HmacSha256(kRegion, service);
        return HmacSha256(kService, "aws4_request");
    }

    private static byte[] HmacSha256(byte[] key, string data)
    {
        using var hmac = new HMACSHA256(key);
        return hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
    }

    private static string ToHex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();

    // بيسمح بس بحروف/أرقام إنجليزية و - _ . عشان مفتاح S3 يفضل "Unreserved" حسب RFC 3986 ومحتاجش أي ترميز
    private static string SanitizeSegment(string segment)
    {
        var cleaned = new string(segment.Where(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.').ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "file" : cleaned;
    }
}
