using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonsaEdu.Application.Common.Interfaces;
using StackExchange.Redis;

namespace MonsaEdu.Infrastructure.Caching;

// تنفيذ حقيقي للكاش الموزّع عن طريق Redis (مكتبة StackExchange.Redis - عميل Redis القياسي
// في عالم .NET). القيم بتتخزن كـ JSON نصي عن طريق System.Text.Json. مسح مجموعة مفاتيح بادئة
// (Prefix، مثلاً "lookups:centers:*") بيتم عن طريق IServer.Keys (بيستخدم أمر SCAN بالتدريج
// جوّه المكتبة نفسها - مش KEYS المباشر اللي بيقفل السيرفر بالكامل لحد ما يخلص لو قاعدة البيانات كبيرة).
//
// ⚠️ نفس تنويه S3/Paymob في المشروع ده: اتكتب بناءً على توثيق StackExchange.Redis المعروف لكن
// ما اتجربش فعليًا مقابل سيرفر Redis حقيقي (الدومين محجوب في بيئة الكتابة) - جرّب تشغيله محليًا
// (docker run -p 6379:6379 redis) قبل الاعتماد عليه في الإنتاج.
public class RedisCacheService : ICacheService
{
    private readonly IConnectionMultiplexer _connection;
    private readonly string _prefix;
    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(IConnectionMultiplexer connection, IOptions<RedisCacheSettings> settings, ILogger<RedisCacheService> logger)
    {
        _connection = connection;
        _prefix = settings.Value.InstanceName;
        _logger = logger;
    }

    private IDatabase Db => _connection.GetDatabase();

    private string BuildKey(string key) => _prefix + key;

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var value = await Db.StringGetAsync(BuildKey(key));
        if (!value.HasValue)
            return default;

        try
        {
            return JsonSerializer.Deserialize<T>((string)value!);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "فشل تحويل قيمة الكاش المخزّنة تحت {CacheKey} من JSON، هيتم تجاهلها كـ Cache Miss", key);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(value);
        await Db.StringSetAsync(BuildKey(key), json, expiration);
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
        => Db.KeyDeleteAsync(BuildKey(key));

    public async Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        var pattern = BuildKey(prefix) + "*";
        var db = Db;

        foreach (var endpoint in _connection.GetEndPoints())
        {
            var server = _connection.GetServer(endpoint);
            if (server.IsReplica)
                continue;

            var keys = server.Keys(pattern: pattern).ToArray();
            if (keys.Length == 0)
                continue;

            await db.KeyDeleteAsync(keys);
        }
    }
}
