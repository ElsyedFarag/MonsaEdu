using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Infrastructure.Caching;

// التنفيذ الافتراضي لو Caching:Provider != "Redis" - كاش في ذاكرة نفس السيرفر، يشتغل من غير
// أي إعداد إضافي أو اعتمادية خارجية، بالظبط زي التخزين المحلي للملفات (LocalDiskFileStorageService)
// أو نمط الـ Stub في الإشعارات: التطبيق يفضل شغال طبيعي من غير Redis، وتفعيله اختياري بالكامل.
//
// ⚠️ مش كاش "موزّع" فعليًا لو التطبيق شغّال على أكتر من Instance وراء Load Balancer - كل Instance
// هيبقى له كاش منفصل في ذاكرته (ممكن يرجّع بيانات مختلفة شوية لحد ما الكاش يتجدد في كل Instance
// على حدة)، فمناسب بس للتشغيل بسيرفر واحد أو للتطوير المحلي. لكاش موزّع حقيقي مشترك بين أكتر من
// سيرفر، غيّر Caching:Provider لـ "Redis" وحط Caching:Redis:ConnectionString حقيقي.
public class MemoryCacheService : ICacheService
{
    private readonly IMemoryCache _cache;

    // IMemoryCache نفسه مش بيدعم استعراض/البحث في المفاتيح المخزّنة فيه، فبنتتبعها هنا بنفسنا
    // عشان نقدر نمسح بادئة (Prefix) كاملة - راجع RemoveByPrefixAsync
    private readonly ConcurrentDictionary<string, byte> _keys = new();

    public MemoryCacheService(IMemoryCache cache)
    {
        _cache = cache;
    }

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
        => Task.FromResult(_cache.TryGetValue(key, out T? value) ? value : default);

    public Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        _cache.Set(key, value, expiration);
        _keys[key] = 0;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        _cache.Remove(key);
        _keys.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    public Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        foreach (var key in _keys.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToList())
        {
            _cache.Remove(key);
            _keys.TryRemove(key, out _);
        }

        return Task.CompletedTask;
    }
}
