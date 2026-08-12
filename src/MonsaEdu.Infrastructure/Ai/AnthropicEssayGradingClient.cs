using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Infrastructure.Ai;

// تكامل مع Anthropic Messages API (https://docs.anthropic.com/en/api/messages) لتقييم أولي
// للإجابات المقالية. بنطلب من النموذج يرجّع JSON منظّم بس (درجة مقترحة + ملاحظة للطالب +
// تعليل مختصر للمدرس + مستوى ثقة) - مفيش أي استنتاج حر بيتحط في الدرجة النهائية من غير مراجعة بشرية.
//
// ⚠️ زي أي استدعاء لنموذج لغوي: النتيجة اقتراح، مش حقيقة مطلقة. ده تصميم مقصود في الطبقات
// الأعلى (Command Handler) مش هنا بس: التصحيح النهائي بيفضل لازم يعدّي على GradeEssayAnswerCommand/
// GradeAssignmentCommand العاديين بقرار المدرس، والاقتراح ده معمول له مفيش تخزين نهائي في قاعدة
// البيانات - بيتحسب وقت الطلب وبس، عشان نضمن إن مفيش درجة "ذكاء اصطناعي" ممكن تتثبّت بالغلط من غير مراجعة
public class AnthropicEssayGradingClient : IEssayGradingAiClient
{
    private const string ApiUrl = "https://api.anthropic.com/v1/messages";
    private const string AnthropicVersion = "2023-06-01";

    private readonly EssayGradingAiSettings _settings;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<AnthropicEssayGradingClient> _logger;

    public AnthropicEssayGradingClient(
        IOptions<EssayGradingAiSettings> settings, IHttpClientFactory httpClientFactory, ILogger<AnthropicEssayGradingClient> logger)
    {
        _settings = settings.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public bool IsEnabled => _settings.Enabled && !string.IsNullOrWhiteSpace(_settings.ApiKey);

    public async Task<EssayGradingSuggestion?> SuggestGradeAsync(EssayGradingRequest request, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
            return null;

        try
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds);

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, ApiUrl);
            httpRequest.Headers.Add("x-api-key", _settings.ApiKey);
            httpRequest.Headers.Add("anthropic-version", AnthropicVersion);

            var payload = new
            {
                model = _settings.Model,
                max_tokens = 700,
                system = BuildSystemPrompt(),
                messages = new[] { new { role = "user", content = BuildUserPrompt(request) } },
            };
            httpRequest.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            var response = await client.SendAsync(httpRequest, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("AI essay grading request failed ({Status}): {Body}", response.StatusCode, body);
                return null;
            }

            var rawText = ExtractResponseText(body);
            return rawText is null ? null : ParseSuggestion(rawText, request.MaxMarks);
        }
        catch (Exception ex)
        {
            // أي خطأ (شبكة، Timeout، JSON غير متوقع...) بيتحوّل لـ null بدل ما يطلع Exception -
            // القرار في الطبقة الأعلى إن التقييم بالذكاء الاصطناعي فشل، فيرجّع المدرس للتصحيح اليدوي عادي
            _logger.LogWarning(ex, "AI essay grading call threw an exception");
            return null;
        }
    }

    private static string BuildSystemPrompt() =>
        "أنت مساعد تصحيح تعليمي. مهمتك تقييم إجابة طالب مقالية وترجع تقييمك بصيغة JSON فقط، " +
        "من غير أي نص قبله أو بعده أو Markdown code fences. الحقول المطلوبة بالظبط: " +
        "suggested_marks (رقم عشري بين صفر والدرجة النهائية المُعطاة)، " +
        "feedback_ar (ملاحظة قصيرة وبنّاءة للطالب بالعربية، جملتين أو ثلاثة)، " +
        "rationale_ar (سطر واحد يشرح للمدرس سبب الدرجة المقترحة)، " +
        "confidence (واحدة بالظبط من: high, medium, low - حسب وضوح صحة/خطأ الإجابة). " +
        "كن منصفًا وموضوعيًا، وخصم درجات جزئيًا للإجابات الناقصة بدل الصفر الكامل إلا لو الإجابة فارغة أو غير متعلقة بالسؤال إطلاقًا.";

    private static string BuildUserPrompt(EssayGradingRequest request)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"نص السؤال: {request.QuestionText}");
        sb.AppendLine($"الدرجة النهائية لهذا السؤال: {request.MaxMarks}");
        if (!string.IsNullOrWhiteSpace(request.ModelAnswerOrRubric))
            sb.AppendLine($"الإجابة النموذجية / معايير التصحيح من المدرس: {request.ModelAnswerOrRubric}");
        sb.AppendLine($"إجابة الطالب: {request.StudentAnswerText}");
        return sb.ToString();
    }

    // بنستخرج أول Text block من رد الـ API - راجع شكل الرد الموثّق في Anthropic Messages API
    // (content هي مصفوفة بلوكات، ممكن يبقى فيها أكتر من نوع بلوك لكن إحنا مستنيين نص بس هنا)
    private static string? ExtractResponseText(string responseBody)
    {
        using var doc = JsonDocument.Parse(responseBody);
        if (!doc.RootElement.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array)
            return null;

        foreach (var block in content.EnumerateArray())
        {
            if (block.TryGetProperty("type", out var type) && type.GetString() == "text"
                && block.TryGetProperty("text", out var text))
                return text.GetString();
        }

        return null;
    }

    private static EssayGradingSuggestion? ParseSuggestion(string rawText, decimal maxMarks)
    {
        // النموذج ملتزم غالبًا بـ JSON خام زي ما طلبنا، لكن بنشيل أي ```json code fence احتياطيًا
        // لو حصل واتلف بيها رغم التعليمات - أرخص من فشل الطلب كله على تفصيلة تنسيق بسيطة
        var cleaned = rawText.Trim();
        if (cleaned.StartsWith("```"))
        {
            var firstNewline = cleaned.IndexOf('\n');
            var lastFence = cleaned.LastIndexOf("```", StringComparison.Ordinal);
            if (firstNewline > 0 && lastFence > firstNewline)
                cleaned = cleaned[(firstNewline + 1)..lastFence].Trim();
        }

        using var doc = JsonDocument.Parse(cleaned);
        var root = doc.RootElement;

        var suggestedMarks = root.GetProperty("suggested_marks").GetDecimal();
        suggestedMarks = Math.Clamp(suggestedMarks, 0, maxMarks); // راجع التعليق أعلى الكلاس - قصّ إجباري للنطاق المنطقي

        var feedback = root.GetProperty("feedback_ar").GetString() ?? "";
        var rationale = root.TryGetProperty("rationale_ar", out var r) ? r.GetString() ?? "" : "";
        var confidenceText = root.TryGetProperty("confidence", out var c) ? c.GetString() : null;

        var confidence = confidenceText?.ToLowerInvariant() switch
        {
            "high" => AiGradingConfidence.High,
            "low" => AiGradingConfidence.Low,
            _ => AiGradingConfidence.Medium,
        };

        return new EssayGradingSuggestion(suggestedMarks, feedback, rationale, confidence);
    }
}
