namespace MonsaEdu.Infrastructure.Payments;

// إعدادات بوابة الدفع (Paymob) - بتتقرأ من قسم "PaymentGateway" في appsettings.json
// معطّلة افتراضيًا (Enabled=false)، فالطريقة الافتراضية زي التحويل البنكي بتفضل تتعامل معاها يدويًا
public class PaymentGatewaySettings
{
    public bool Enabled { get; set; }
    public string ApiKey { get; set; } = "";
    public string HmacSecret { get; set; } = "";
    public string IframeId { get; set; } = "";

    // Integration ID مختلف لكل طريقة دفع متسجلة في حساب Paymob (بطاقة/محفظة إلكترونية/فودافون كاش)
    // المفتاح هو اسم الـ PaymentMethod (enum) زي ما هو: "Card", "Wallet", "VodafoneCash"
    public Dictionary<string, int> IntegrationIds { get; set; } = new();
}
