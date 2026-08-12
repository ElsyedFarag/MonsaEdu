namespace MonsaEdu.Application.Common.Interfaces;

// واجهة الكاش الموزّع (Distributed Cache) - التنفيذ الفعلي في طبقة Infrastructure بيبقى إما
// Redis (لو Caching:Provider = "Redis" ومعاه ConnectionString حقيقي) أو كاش في ذاكرة السيرفر
// كافتراضي يشتغل من غير أي إعداد إضافي أو اعتمادية خارجية - نفس فلسفة FileStorage/PaymentGateway
// في المشروع ده (يشتغل من غيره، تفعيله اختياري). راجع MonsaEdu.Infrastructure/Caching.
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default);

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);

    // بيمسح كل المفاتيح اللي بتبدأ بالـ prefix ده (من غير "*" في الآخر - راجع
    // ICacheInvalidatingCommand اللي بيتعامل مع علامة الـ "*" قبل ما ينادي الدالة دي)
    Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default);
}
