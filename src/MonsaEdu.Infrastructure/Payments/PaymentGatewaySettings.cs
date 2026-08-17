namespace MonsaEdu.Infrastructure.Payments;

// إعدادات بوابة الدفع (Paymob) - بتتقرأ من قسم "PaymentGateway" في appsettings.json
// معطّلة افتراضيًا (Enabled=false)، فالطريقة الافتراضية زي التحويل البنكي بتفضل تتعامل معاها يدويًا
public class PaymentGatewaySettings
{
    public bool Enabled { get; set; }
    public string ApiKey { get; set; } = "";
    public string HmacSecret { get; set; } = "";

    // ⚠️ كل Integration في Paymob ليه Checkout iframe مخصص له في الداشبورد - مينفعش نستخدم
    // نفس الـ iframe لكل طرق الدفع (لو عملت كده، الواجهة اللي هتظهر دايمًا هتبقى واجهة أول Integration
    // اتربط بيه الـ iframe، حتى لو الـ payment_token خاص بطريقة دفع تانية).
    // المفتاح هو اسم الـ PaymentMethod (enum) زي ما هو: "Card", "Wallet", "VodafoneCash"
    public Dictionary<string, string> IframeIds { get; set; } = new();

    // Integration ID مختلف لكل طريقة دفع متسجلة في حساب Paymob (بطاقة/محفظة إلكترونية/فودافون كاش)
    // المفتاح هو اسم الـ PaymentMethod (enum) زي ما هو: "Card", "Wallet", "VodafoneCash"
    public Dictionary<string, int> IntegrationIds { get; set; } = new();
}
