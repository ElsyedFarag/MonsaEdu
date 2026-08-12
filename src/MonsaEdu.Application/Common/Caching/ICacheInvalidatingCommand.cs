namespace MonsaEdu.Application.Common.Caching;

// علّم أي Command بالواجهة دي عشان يمسح مفاتيح كاش معيّنة تلقائيًا بعد ما ينفّذ بنجاح (عن طريق
// CacheInvalidationBehaviour) - مهم عشان لو مثلاً الإدارة عدّلت محافظة أو أضافت إعلان جديد، أي
// Query متخزّنة في الكاش من قبل كده ما تفضلش ترجّع بيانات قديمة (Stale Cache).
//
// أي مفتاح في القائمة بينتهي بـ "*" بيتعامل معاه كـ Prefix (بيمسح كل المفاتيح اللي بتبدأ بيه)
// بدل مفتاح واحد بالظبط - مفيد لو نفس الـ Query بترجع نتايج مختلفة حسب باراميتر (مثلاً
// GetCentersQuery لكل GovernorateId على حدة).
public interface ICacheInvalidatingCommand
{
    string[] CacheKeysToInvalidate { get; }
}
