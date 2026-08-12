using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Common.Interfaces;

// طبقة تجريد لبوابة الدفع الفعلية (Paymob) - نفس فكرة INotificationDispatcher:
// الـ Application ميعرفش تفاصيل التكامل، بس بيطلب "أنشئلي جلسة دفع" ويرجعله رابط تحويل المستخدم للدفع عليه،
// وبيطلب منه يتحقق من توقيع أي استدعاء Webhook قبل ما يوثق بيه
public interface IPaymentGatewayClient
{
    // بيرجع null لو الطريقة دي مش مفعّلة/متكاملة (زي التحويل البنكي اليدوي) فيفضل الدفع Pending لحد المراجعة اليدوية
    Task<PaymentCheckoutSession?> CreateCheckoutSessionAsync(PaymentCheckoutRequest request, CancellationToken cancellationToken = default);

    // بياخد جسم طلب الـ Webhook الخام زي ما جه من البوابة + الـ HMAC المرفق، ويتحقق من التوقيع بنفسه.
    // لو التوقيع غلط بيرجع null (يعني ارفض الطلب) - الـ Controller/Handler مبيبنيش أي قرار على بيانات مش موثقة
    PaymobCallbackResult? VerifyAndParseCallback(string rawJsonBody, string? receivedHmac);
}

public record PaymentCheckoutRequest(
    int PaymentId, PaymentMethod Method, decimal AmountEgp,
    string CustomerName, string? CustomerEmail, string? CustomerPhone);

public record PaymentCheckoutSession(string RedirectUrl);

// نتيجة موثوقة (بعد التحقق من الـ HMAC) لعملية دفع - الـ PaymentId هنا جاي من merchant_order_id
// اللي إحنا بعتناه وقت إنشاء عملية الدفع، مش قيمة بيبعتها العميل مباشرة
public record PaymobCallbackResult(int PaymentId, string TransactionId, bool Success, decimal AmountEgp);
