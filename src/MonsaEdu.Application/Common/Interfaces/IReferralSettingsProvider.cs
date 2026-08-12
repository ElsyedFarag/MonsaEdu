namespace MonsaEdu.Application.Common.Interfaces;

// بتعزل Handlers طبقة Application عن مكان تخزين إعدادات نظام الإحالة الفعلي (appsettings.json عبر
// IOptions في Infrastructure) - نفس مبدأ IFileStorageService/IPaymentGatewayClient بالظبط.
// راجع التنفيذ الحقيقي في MonsaEdu.Infrastructure/Referrals/ReferralSettingsProvider.cs
public interface IReferralSettingsProvider
{
    // لو false، النظام كله بيتجاهل تمامًا: مفيش مكافآت جديدة تتضاف، ومفيش خصم ترحيبي تلقائي -
    // لكن أكواد الإحالة وأرصدة المحافظ القديمة بتفضل موجودة وقابلة للاستخدام (مش بيتصفروا)
    bool Enabled { get; }

    // المبلغ (بالجنيه) اللي بيتضاف لمحفظة الطالب المُحيل أول ما المُحال يعمل أول اشتراك ناجح
    decimal ReferrerRewardAmount { get; }

    // نسبة الخصم التلقائي على أول عملية دفع للمستخدم المُحال (لو معندوش كوبون مُدخل يدويًا)
    decimal ReferredDiscountPercentage { get; }
}
