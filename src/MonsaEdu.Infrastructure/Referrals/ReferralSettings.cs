namespace MonsaEdu.Infrastructure.Referrals;

// بتتقرأ من قسم "Referral" في appsettings.json - نفس نمط PaymentGatewaySettings/EssayGradingAiSettings
// بالظبط (مفعّل افتراضيًا هنا لأنه عكس البوابات الخارجية، النظام ده داخلي بالكامل ومالوش أي اعتمادية
// على بيانات اعتماد خارجية، فمفيش سبب يتعطّل افتراضيًا)
public class ReferralSettings
{
    public bool Enabled { get; set; } = true;
    public decimal ReferrerRewardAmount { get; set; } = 50m;
    public decimal ReferredDiscountPercentage { get; set; } = 10m;
}
