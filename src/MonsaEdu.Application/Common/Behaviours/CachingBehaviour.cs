using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Common.Behaviours;

// يشتغل قبل أي Query بتطبّق ICacheableQuery (راجعها للتفاصيل): بيحاول يجيب النتيجة من الكاش
// الموزّع الأول، ولو مش موجودة (Cache Miss) بينادي الـ Handler الحقيقي وبعدين يخزّن النتيجة
// للمرة الجاية. شفاف تمامًا لأي Handler - مفيش أي تعديل مطلوب عليه، بس تطبيق الواجهة على الـ
// Query نفسها. لو الكاش نفسه واقع أو فيه مشكلة اتصال (خصوصًا مع Redis)، بيتم تجاهل الخطأ
// والتعامل مع الطلب عادي كأنه Cache Miss - مفروض عطل الكاش ميوقفش التطبيق أبدًا.
public class CachingBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ICacheService _cache;
    private readonly TimeSpan _defaultExpiration;
    private readonly ILogger<CachingBehaviour<TRequest, TResponse>> _logger;

    public CachingBehaviour(ICacheService cache, IOptions<CacheOptions> options, ILogger<CachingBehaviour<TRequest, TResponse>> logger)
    {
        _cache = cache;
        _defaultExpiration = TimeSpan.FromMinutes(options.Value.DefaultExpirationMinutes);
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        if (request is not ICacheableQuery cacheable || string.IsNullOrEmpty(cacheable.CacheKey))
            return await next();

        var cacheKey = cacheable.CacheKey;

        try
        {
            var cached = await _cache.GetAsync<TResponse>(cacheKey, cancellationToken);
            if (cached is not null)
                return cached;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "فشل قراءة الكاش للمفتاح {CacheKey}، هيتم تجاهل الكاش والاستمرار عادي (Cache Miss)", cacheKey);
        }

        var response = await next();

        if (response is not null)
        {
            try
            {
                await _cache.SetAsync(cacheKey, response, cacheable.Expiration ?? _defaultExpiration, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "فشل تخزين نتيجة {CacheKey} في الكاش", cacheKey);
            }
        }

        return response;
    }
}
