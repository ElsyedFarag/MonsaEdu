using Microsoft.Extensions.Logging;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Infrastructure.Storage;

// تنفيذ بسيط عن طريق HttpClient عادي - يشتغل مع أي مزوّد تخزين (محلي أو S3/متوافق) لأن الاتنين
// بيرجعوا رابط عام قابل للتحميل مباشرة (راجع IFileStorageService.UploadAsync). حد أقصى لحجم الملف
// (10 ميجا) عشان منبعتش ملفات ضخمة لنموذج الذكاء الاصطناعي من غير داعي (تكلفة/Timeout)
public class HttpRemoteFileDownloader : IRemoteFileDownloader
{
    private const long MaxBytes = 10 * 1024 * 1024;

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<HttpRemoteFileDownloader> _logger;

    public HttpRemoteFileDownloader(IHttpClientFactory httpClientFactory, ILogger<HttpRemoteFileDownloader> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<DownloadedFile?> DownloadAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileUrl) || !Uri.TryCreate(fileUrl, UriKind.Absolute, out var uri))
            return null;

        try
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(20);

            using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (!response.IsSuccessStatusCode)
                return null;

            if (response.Content.Headers.ContentLength is > MaxBytes)
                return null;

            var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            if (bytes.Length > MaxBytes)
                return null;

            return new DownloadedFile(bytes, response.Content.Headers.ContentType?.MediaType);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "فشل تحميل الملف {Url} لاستخدامه مع الذكاء الاصطناعي", fileUrl);
            return null;
        }
    }
}
