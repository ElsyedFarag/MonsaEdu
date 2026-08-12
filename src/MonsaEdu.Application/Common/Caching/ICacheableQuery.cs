namespace MonsaEdu.Application.Common.Caching;

// علّم أي Query بالواجهة دي عشان نتيجته تتخزّن تلقائيًا في الكاش الموزّع (Redis، أو الذاكرة لو
// Redis مش مفعّل) عن طريق CachingBehaviour - من غير أي تعديل على الـ Handler نفسه. مناسب بس
// للاستعلامات اللي بياناتها شبه ثابتة أو بطيئة التغيير (قوائم Lookups، المدرسين المميزين
// بالصفحة الرئيسية..)، مش لأي استعلام بيانه بيتغيّر مع كل طلب (زي بيانات مستخدم معيّن).
//
// لو CacheKey رجّع null أو فاضي لطلب معيّن (مثلاً بحث بكلمة مختلفة كل مرة)، بيتجاهل الكاش
// لطلب ده بس من غير ما يأثر على باقي الطلبات لنفس الـ Query.
public interface ICacheableQuery
{
    string? CacheKey { get; }

    // null = يستخدم Caching:DefaultExpirationMinutes من appsettings.json
    TimeSpan? Expiration => null;
}
