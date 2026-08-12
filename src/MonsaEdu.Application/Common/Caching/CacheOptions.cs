namespace MonsaEdu.Application.Common.Caching;

// إعدادات الكاش العامة (قسم "Caching" في appsettings.json) - المدة الافتراضية بتتطبّق لو الـ
// Query نفسها مش محددة مدة صلاحية خاصة بيها (راجع ICacheableQuery.Expiration). اختيار المزوّد
// الفعلي (Redis أو الذاكرة) بيتحدد في MonsaEdu.Infrastructure.DependencyInjection عن طريق
// Caching:Provider، مش هنا، عشان طبقة Application تفضل من غير أي اعتمادية على تفاصيل التخزين.
public class CacheOptions
{
    public int DefaultExpirationMinutes { get; set; } = 15;
}
