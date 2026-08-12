using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Infrastructure.Ai;

// تكامل مع Anthropic Messages API لمساعد الطالب الدراسي (بند 3.14 في وثيقة المتطلبات):
// محادثة تفاعلية عامة + اقتراح خطة مذاكرة مبنية على بيانات أداء حقيقية من قاعدة البيانات
// (راجع GenerateStudyPlanCommandHandler لمعرفة منين بييجي StudentPerformanceSnapshot)
public class AnthropicStudyAssistantAiClient : IStudyAssistantAiClient
{
    private const string ApiUrl = "https://api.anthropic.com/v1/messages";
    private const string AnthropicVersion = "2023-06-01";

    private readonly StudyAssistantAiSettings _settings;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<AnthropicStudyAssistantAiClient> _logger;

    public AnthropicStudyAssistantAiClient(
        IOptions<StudyAssistantAiSettings> settings, IHttpClientFactory httpClientFactory, ILogger<AnthropicStudyAssistantAiClient> logger)
    {
        _settings = settings.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public bool IsEnabled => _settings.Enabled && !string.IsNullOrWhiteSpace(_settings.ApiKey);

    public async Task<string?> AskAsync(StudyAssistantChatRequest request, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
            return null;

        var systemPrompt =
            "أنت مساعد دراسي ودود لطلاب منصة تعليمية عربية (المرحلة الإعدادية والثانوية غالبًا). " +
            "مهمتك تساعد الطالب يفهم المفاهيم الدراسية، تجاوب على أسئلته العلمية، وتقترح طرق مذاكرة مفيدة. " +
            "ردودك لازم تكون بالعربية، واضحة ومختصرة قدر الإمكان (فقرات قصيرة أو نقاط)، وبأسلوب مشجّع وصبور. " +
            "لو الطالب سأل سؤال في مادة غير دراسية أو غير مناسب، وجّهه بلطف لسؤال دراسي بدل ما تجاوب أو ترفض بجفاف. " +
            "لو مش متأكد من إجابة دقيقة (خصوصًا في تفاصيل منهج معين)، قول كده بوضوح واقترح إنه يرجع لمدرسه/كتابه المدرسي.";
        if (!string.IsNullOrWhiteSpace(request.CourseContext))
            systemPrompt += $" الطالب حاليًا بيذاكر مادة: {request.CourseContext} - خد بالك من السياق ده لو مناسب.";

        var messages = new List<object>();
        foreach (var turn in request.History)
        {
            var role = string.Equals(turn.Role, "assistant", StringComparison.OrdinalIgnoreCase) ? "assistant" : "user";
            messages.Add(new { role, content = turn.Content });
        }
        messages.Add(new { role = "user", content = request.Message });

        var rawText = await SendAsync(systemPrompt, messages, maxTokens: 800, cancellationToken);
        return rawText?.Trim();
    }

    public async Task<StudyPlanSuggestion?> SuggestStudyPlanAsync(StudentPerformanceSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
            return null;

        var systemPrompt =
            "أنت مستشار دراسي بتحلّل أداء طالب في منصة تعليمية عربية وتقترح خطة مذاكرة أسبوعية عملية. " +
            "ارجع النتيجة بصيغة JSON فقط، من غير أي نص قبله أو بعده أو Markdown code fences. الشكل المطلوب بالظبط: " +
            "{\"overview_ar\": string (تعليق عام قصير 2-3 جمل عن مستوى الطالب الحالي بأسلوب متشجّع)، " +
            "\"focus_areas_ar\": [string, ...] (٢ إلى ٥ نقاط تركيز محددة بناءً على أضعف المواد)، " +
            "\"weekly_actions_ar\": [string, ...] (٣ إلى ٦ خطوات عملية أسبوعية قابلة للتنفيذ)}. " +
            "كن محددًا وواقعيًا، وابني كلامك على الأرقام المُعطاة فعلًا بدل تعميمات فاضية. لو البيانات قليلة جدًا " +
            "(مفيش درجات كفاية)، وضّح كده في overview_ar واقترح خطوات عامة لبناء عادة مذاكرة منتظمة بدل تحليل مفصّل.";

        var userText = new StringBuilder();
        if (snapshot.TotalGradedItems == 0)
        {
            userText.AppendLine("الطالب لسه معندوش أي امتحانات أو واجبات متصححة كفاية لتحليل حقيقي.");
        }
        else
        {
            userText.AppendLine($"المتوسط العام الحالي: {snapshot.OverallAveragePercent:0.#}% (عبر {snapshot.TotalGradedItems} عنصر متصحّح)");
            if (snapshot.TrendPercent is not null)
                userText.AppendLine($"اتجاه الأداء مؤخرًا: {(snapshot.TrendPercent >= 0 ? "تحسّن" : "تراجع")} بمقدار {Math.Abs(snapshot.TrendPercent.Value):0.#} نقطة مئوية");

            userText.AppendLine("أضعف المواد (الأقل متوسطًا أولًا):");
            foreach (var w in snapshot.WeakSubjects.Take(5))
                userText.AppendLine($"- {w.SubjectName}: متوسط {w.AveragePercent:0.#}% عبر {w.ItemsCount} عنصر");
        }

        if (snapshot.TotalAttendanceRecords > 0 && snapshot.AttendanceRatePercent is not null)
            userText.AppendLine($"نسبة حضور الحصص المباشرة: {snapshot.AttendanceRatePercent:0.#}% (من {snapshot.TotalAttendanceRecords} حصة مسجّلة)");

        var messages = new List<object> { new { role = "user", content = userText.ToString() } };

        var rawText = await SendAsync(systemPrompt, messages, maxTokens: 900, cancellationToken);
        if (rawText is null)
            return null;

        try
        {
            return ParseStudyPlan(rawText);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "فشل تحليل رد الذكاء الاصطناعي لخطة المذاكرة");
            return null;
        }
    }

    private async Task<string?> SendAsync(string systemPrompt, List<object> messages, int maxTokens, CancellationToken cancellationToken)
    {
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
                max_tokens = maxTokens,
                system = systemPrompt,
                messages,
            };
            httpRequest.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            var response = await client.SendAsync(httpRequest, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("AI study assistant request failed ({Status}): {Body}", response.StatusCode, body);
                return null;
            }

            return ExtractResponseText(body);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AI study assistant call threw an exception");
            return null;
        }
    }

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

    private static StudyPlanSuggestion ParseStudyPlan(string rawText)
    {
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

        var overview = root.TryGetProperty("overview_ar", out var o) ? o.GetString() ?? "" : "";

        List<string> ReadList(string propName)
        {
            var result = new List<string>();
            if (root.TryGetProperty(propName, out var arr) && arr.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in arr.EnumerateArray())
                {
                    var text = item.GetString();
                    if (!string.IsNullOrWhiteSpace(text))
                        result.Add(text);
                }
            }
            return result;
        }

        return new StudyPlanSuggestion(overview, ReadList("focus_areas_ar"), ReadList("weekly_actions_ar"));
    }
}
