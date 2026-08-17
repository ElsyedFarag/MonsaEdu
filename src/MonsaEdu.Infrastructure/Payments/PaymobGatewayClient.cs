using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Infrastructure.Payments;

// تكامل حقيقي مع Paymob (أشهر بوابة دفع إلكتروني في مصر) عن طريق استدعاء الـ REST API مباشرة بـ HttpClient
// (من غير أي SDK/مكتبة NuGet إضافية). التوثيق الرسمي: https://docs.paymob.com/docs/accept-standard-redirect
//
// ⚠️ ملحوظة مهمة: ترتيب الحقول المستخدم في حساب HMAC واسم حقل الـ Callback (obj.order.merchant_order_id)
// موثّق من Paymob وقت كتابة هذا الكود، لكن بوابات الدفع بتعدّل توثيقها من وقت للتاني.
// قبل التشغيل الفعلي (Production)، راجع أحدث توثيق Paymob وتأكد إن الترتيب والحقول لسه مطابقة،
// وجرّب عملية دفع تجريبية (Test Mode) كاملة قبل ما تفتح القناة دي لمستخدمين حقيقيين.
public class PaymobGatewayClient : IPaymentGatewayClient
{
    // الترتيب ده محدد بدقة من توثيق Paymob لحساب الـ HMAC - أي تغيير في الترتيب هيخلي التحقق يفشل دايمًا
    private static readonly string[] HmacFieldOrder =
    [
        "amount_cents", "created_at", "currency", "error_occured", "has_parent_transaction", "id",
        "integration_id", "is_3d_secure", "is_auth", "is_capture", "is_refunded", "is_standalone_payment",
        "is_voided", "order.id", "owner", "pending", "source_data.pan", "source_data.sub_type",
        "source_data.type", "success"
    ];

    private readonly PaymentGatewaySettings _settings;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<PaymobGatewayClient> _logger;

    public PaymobGatewayClient(IOptions<PaymentGatewaySettings> settings, IHttpClientFactory httpClientFactory, ILogger<PaymobGatewayClient> logger)
    {
        _settings = settings.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<PaymentCheckoutSession?> CreateCheckoutSessionAsync(PaymentCheckoutRequest request, CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled)
            return null;

        if (!_settings.IntegrationIds.TryGetValue(request.Method.ToString(), out var integrationId))
            return null; // طريقة الدفع دي مش متكاملة مع البوابة (زي التحويل البنكي) - تفضل تتعامل معاها يدويًا

        var client = _httpClientFactory.CreateClient();
        var amountCents = (int)Math.Round(request.AmountEgp * 100);

        // 1) الحصول على Auth Token
        var authResponse = await client.PostAsJsonAsyncCompat("https://accept.paymob.com/api/auth/tokens",
            new { api_key = _settings.ApiKey }, cancellationToken);
        var authToken = await ReadRequiredStringAsync(authResponse, "token", cancellationToken);

        // 2) إنشاء طلب (Order) - merchant_order_id بيحمل رقم الدفعة عندنا، عشان نقدر نربط الـ Webhook بيها بأمان لاحقًا
        var orderResponse = await client.PostAsJsonAsyncCompat("https://accept.paymob.com/api/ecommerce/orders",
            new
            {
                auth_token = authToken,
                delivery_needed = false,
                amount_cents = amountCents,
                currency = "EGP",
                merchant_order_id = request.PaymentId.ToString(),
                items = Array.Empty<object>()
            }, cancellationToken);
        var orderId = await ReadRequiredIntAsync(orderResponse, "id", cancellationToken);

        // 3) الحصول على Payment Key لفتح صفحة الدفع (iframe)
        var nameParts = request.CustomerName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var firstName = nameParts.ElementAtOrDefault(0) ?? "Student";
        var lastName = nameParts.ElementAtOrDefault(1) ?? "Student";

        var keyResponse = await client.PostAsJsonAsyncCompat("https://accept.paymob.com/api/acceptance/payment_keys",
            new
            {
                auth_token = authToken,
                amount_cents = amountCents,
                expiration = 3600,
                order_id = orderId,
                currency = "EGP",
                integration_id = integrationId,
                billing_data = new
                {
                    first_name = firstName,
                    last_name = lastName,
                    email = request.CustomerEmail ?? "no-reply@monsaedu.com",
                    phone_number = request.CustomerPhone ?? "NA",
                    apartment = "NA",
                    floor = "NA",
                    street = "NA",
                    building = "NA",
                    city = "NA",
                    state = "NA",
                    country = "EG",
                    postal_code = "NA",
                    shipping_method = "NA"
                }
            }, cancellationToken);
        var paymentToken = await ReadRequiredStringAsync(keyResponse, "token", cancellationToken);

        // لازم نستخدم iframe مطابق لطريقة الدفع المُختارة، مش iframe ثابت لكل الحالات - غير كده
        // الواجهة اللي بتظهر للمستخدم هتبقى دايمًا واجهة الطريقة اللي اتربط بيها الـ iframe الثابت
        // (مثلًا بطاقة) حتى لو المستخدم اختار محفظة إلكترونية أو فودافون كاش
        if (!_settings.IframeIds.TryGetValue(request.Method.ToString(), out var iframeId))
            throw new InvalidOperationException(
                $"لا يوجد iframe مُعرّف لطريقة الدفع '{request.Method}' في إعدادات PaymentGateway:IframeIds");

        var redirectUrl = $"https://accept.paymob.com/api/acceptance/iframes/{iframeId}?payment_token={paymentToken}";
        return new PaymentCheckoutSession(redirectUrl);
    }

    public PaymobCallbackResult? VerifyAndParseCallback(string rawJsonBody, string? receivedHmac)
    {
        if (string.IsNullOrWhiteSpace(receivedHmac))
        {
            _logger.LogWarning("استدعاء Webhook من Paymob وصل من غير توقيع HMAC - مرفوض");
            return null;
        }

        JsonElement obj;
        try
        {
            using var doc = JsonDocument.Parse(rawJsonBody);
            obj = doc.RootElement.TryGetProperty("obj", out var o) ? o.Clone() : doc.RootElement.Clone();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "فشل تحليل جسم استدعاء Paymob Webhook");
            return null;
        }

        var concatenated = new StringBuilder();
        foreach (var field in HmacFieldOrder)
        {
            concatenated.Append(GetFieldValue(obj, field));
        }

        var computedHmac = ComputeHmacSha512Hex(concatenated.ToString(), _settings.HmacSecret);

        // بنستخدم مقارنة بوقت ثابت (Constant-Time) بدل == العادية عشان نمنع Timing Attack نظريًا -
        // مقارنة == العادية بتوقف عند أول حرف مختلف، فزمن الاستجابة ممكن يسرّب معلومة عن مدى تطابق
        // كل حرف بالتدريج لمهاجم صبور بيقيس فروق الميلي ثانية. الطول لازم يتطابق الأول لأن
        // FixedTimeEquals بيرمي Exception لو الطولين مختلفين
        var receivedHmacBytes = Encoding.UTF8.GetBytes(receivedHmac.ToLowerInvariant());
        var computedHmacBytes = Encoding.UTF8.GetBytes(computedHmac.ToLowerInvariant());
        var hmacMatches = receivedHmacBytes.Length == computedHmacBytes.Length &&
            CryptographicOperations.FixedTimeEquals(receivedHmacBytes, computedHmacBytes);

        if (!hmacMatches)
        {
            _logger.LogWarning("توقيع HMAC غير مطابق لاستدعاء Paymob Webhook - العملية مرفوضة");
            return null;
        }

        try
        {
            var merchantOrderIdText = obj.GetProperty("order").GetProperty("merchant_order_id").GetString();
            if (!int.TryParse(merchantOrderIdText, out var paymentId))
            {
                _logger.LogWarning("merchant_order_id غير صالح في استدعاء Paymob Webhook: {Value}", merchantOrderIdText);
                return null;
            }

            var transactionId = obj.GetProperty("id").GetRawText();
            var success = obj.GetProperty("success").GetBoolean();
            var amountCents = obj.GetProperty("amount_cents").GetInt64();

            return new PaymobCallbackResult(paymentId, transactionId, success, amountCents / 100m);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "فشل استخراج بيانات العملية من استدعاء Paymob Webhook الموقّع");
            return null;
        }
    }

    // بيرجع القيمة النصية للحقل زي ما هي متوقعة في حساب الـ HMAC (أرقام/بوليان من غير علامات اقتباس، نصوص من غيرها كمان)
    // بيدعم حقول متداخلة زي "order.id" و"source_data.pan"
    private static string GetFieldValue(JsonElement root, string dottedPath)
    {
        var current = root;
        foreach (var segment in dottedPath.Split('.'))
        {
            if (!current.TryGetProperty(segment, out var next))
                return "";
            current = next;
        }

        return current.ValueKind switch
        {
            JsonValueKind.String => current.GetString() ?? "",
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Null or JsonValueKind.Undefined => "",
            _ => current.GetRawText()
        };
    }

    private static string ComputeHmacSha512Hex(string data, string secret)
    {
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static async Task<string> ReadRequiredStringAsync(HttpResponseMessage response, string property, CancellationToken cancellationToken)
    {
        var json = await EnsureSuccessAndReadAsync(response, cancellationToken);
        return json.GetProperty(property).GetString()
            ?? throw new InvalidOperationException($"Paymob response missing string property '{property}'");
    }

    private static async Task<int> ReadRequiredIntAsync(HttpResponseMessage response, string property, CancellationToken cancellationToken)
    {
        var json = await EnsureSuccessAndReadAsync(response, cancellationToken);
        return json.GetProperty(property).GetInt32();
    }

    private static async Task<JsonElement> EnsureSuccessAndReadAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Paymob request failed ({response.StatusCode}): {body}");

        using var doc = JsonDocument.Parse(body);
        return doc.RootElement.Clone();
    }
}

// Extension بسيط لتبسيط إرسال JSON مع HttpClient من غير الحاجة لتكرار الكود في كل استدعاء
internal static class HttpClientJsonExtensions
{
    public static async Task<HttpResponseMessage> PostAsJsonAsyncCompat(this HttpClient client, string url, object payload, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(payload);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        return await client.PostAsync(url, content, cancellationToken);
    }
}
