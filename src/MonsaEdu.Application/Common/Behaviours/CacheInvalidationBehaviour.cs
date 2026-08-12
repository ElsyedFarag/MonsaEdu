using MediatR;
using Microsoft.Extensions.Logging;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Common.Behaviours;

// يشتغل بعد أي Command بتطبّق ICacheInvalidatingCommand، وبعد ما ينفّذ بنجاح (لو رمى Exception
// مش هيوصل هنا خالص - راجع ترتيب MediatR Pipeline)، بيمسح كل المفاتيح المحددة من الكاش الموزّع.
// نفس فلسفة CachingBehaviour: أي عطل في الكاش بيتسجّل في اللوج بس ومبيوقفش تنفيذ الـ Command
// نفسه، لأنه أصلاً نفّذ بنجاح خلاص جوه قاعدة البيانات.
public class CacheInvalidationBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ICacheService _cache;
    private readonly ILogger<CacheInvalidationBehaviour<TRequest, TResponse>> _logger;

    public CacheInvalidationBehaviour(ICacheService cache, ILogger<CacheInvalidationBehaviour<TRequest, TResponse>> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var response = await next();

        if (request is ICacheInvalidatingCommand invalidator && invalidator.CacheKeysToInvalidate.Length > 0)
        {
            foreach (var key in invalidator.CacheKeysToInvalidate)
            {
                try
                {
                    if (key.EndsWith('*'))
                        await _cache.RemoveByPrefixAsync(key[..^1], cancellationToken);
                    else
                        await _cache.RemoveAsync(key, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "فشل إبطال مفتاح الكاش {CacheKey} بعد تنفيذ {RequestType}", key, typeof(TRequest).Name);
                }
            }
        }

        return response;
    }
}
