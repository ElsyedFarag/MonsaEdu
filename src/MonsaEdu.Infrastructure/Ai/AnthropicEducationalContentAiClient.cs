using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Infrastructure.Ai;

// تكامل مع Anthropic Messages API لميزتين مرتبطين ببعض (بند 3.14 في وثيقة المتطلبات):
// "توليد امتحانات تلقائيًا من محتوى الدرس" و"تلخيص الدروس وتوليد أسئلة من ملفات PDF".
//
// ملحوظة تصميم مهمة: مفيش في المشروع أي مكتبة استخراج نص من PDF (زي PdfPig/iText)، وده مقصود -
// Anthropic Messages API بيقدر يقرأ محتوى ملف PDF مباشرة كـ "document" content block (بايتات
// الملف نفسها بصيغة Base64)، فمحتاجينش نستخرج النص بأنفسنا خالص، وده أدق كمان (النموذج بيشوف
// نفس الشكل اللي المستخدم شافه: صور، جداول، تنسيق...) - راجع GenerateExamQuestionsCommandHandler
// وSummarizeLessonCommandHandler لمعرفة منين بييجي الـ PdfBase64 ده (تحميل أول ملف PDF مرفق بالدرس)
//
// زي كل تكاملات الذكاء الاصطناعي التانية هنا: أي نتيجة هي اقتراح للمراجعة البشرية بس -
// الأسئلة المولّدة مبتتحفظش تلقائيًا في بنك الأسئلة (راجع SaveGeneratedQuestionsCommand)،
// والملخّص مش بديل عن مشاهدة/قراءة الدرس، مجرد أداة مساعدة
public class AnthropicEducationalContentAiClient : IEducationalContentAiClient
{
    private const string ApiUrl = "https://api.anthropic.com/v1/messages";
    private const string AnthropicVersion = "2023-06-01";

    private readonly EducationalContentAiSettings _settings;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<AnthropicEducationalContentAiClient> _logger;

    public AnthropicEducationalContentAiClient(
        IOptions<EducationalContentAiSettings> settings, IHttpClientFactory httpClientFactory, ILogger<AnthropicEducationalContentAiClient> logger)
    {
        _settings = settings.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public bool IsEnabled => _settings.Enabled && !string.IsNullOrWhiteSpace(_settings.ApiKey);

    public async Task<GeneratedQuestionsResult?> GenerateQuestionsAsync(GenerateQuestionsAiRequest request, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
            return null;

        var systemPrompt =
            "أنت مساعد تربوي بيولّد أسئلة اختبار عالية الجودة لمنصة تعليمية عربية. مهمتك تولّد أسئلة بناءً على " +
            "المحتوى المُعطى (عنوان/وصف الدرس، وملف PDF مرفق لو موجود) وترجع النتيجة بصيغة JSON فقط، من غير أي " +
            "نص قبله أو بعده أو Markdown code fences. الشكل المطلوب بالظبط: " +
            "{\"questions\": [{\"question_text\": string, \"question_type\": \"MCQ\" أو \"TrueFalse\", " +
            "\"difficulty\": \"Easy\" أو \"Medium\" أو \"Hard\", " +
            "\"choices\": [{\"choice_text\": string, \"is_correct\": boolean}]}]}. " +
            "لأسئلة MCQ: أربع اختيارات بالظبط، واحد صح بس. لأسئلة TrueFalse: اختياران بالظبط (صح/خطأ)، واحد صح بس. " +
            "الأسئلة لازم تكون بالعربية، واضحة، وتقيس فهم فعلي للمحتوى مش حفظ سطحي، ومتنوعة الصعوبة حسب المطلوب. " +
            "لو المحتوى المُعطى مش كافي لتوليد أسئلة ذات معنى، رجّع مصفوفة questions فاضية بدل ما تختلق أسئلة عشوائية.";

        var userText = new StringBuilder();
        userText.AppendLine($"عنوان الدرس: {request.LessonTitle}");
        userText.AppendLine($"المادة: {request.CourseTitle} - {request.SubjectName}");
        if (!string.IsNullOrWhiteSpace(request.SourceText))
            userText.AppendLine($"وصف/محتوى إضافي كتبه المدرس: {request.SourceText}");
        if (!string.IsNullOrWhiteSpace(request.ExtraInstructions))
            userText.AppendLine($"تعليمات إضافية من المدرس: {request.ExtraInstructions}");
        userText.AppendLine($"عدد الأسئلة المطلوب: {request.QuestionCount}");
        userText.AppendLine($"نوع الأسئلة المطلوب: {(request.QuestionType == QuestionType.TrueFalse ? "صح/خطأ" : "اختيار من متعدد")}");
        userText.AppendLine($"مستوى الصعوبة المطلوب: {request.Difficulty}");
        if (!string.IsNullOrWhiteSpace(request.PdfBase64))
            userText.AppendLine("مرفق كمان ملف PDF بمحتوى الدرس - استخدمه كمصدر أساسي لتوليد الأسئلة.");

        var content = BuildContentBlocks(userText.ToString(), request.PdfBase64);

        var rawText = await SendAsync(systemPrompt, content, maxTokens: 2000, cancellationToken);
        if (rawText is null)
            return null;

        try
        {
            return ParseGeneratedQuestions(rawText, request.QuestionType, request.Difficulty);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "فشل تحليل رد الذكاء الاصطناعي لتوليد الأسئلة");
            return null;
        }
    }

    public async Task<LessonSummaryResult?> SummarizeAsync(SummarizeContentAiRequest request, CancellationToken cancellationToken = default)
    {
        if (!IsEnabled)
            return null;

        var systemPrompt =
            "أنت مساعد تربوي بتلخّص محتوى دروس تعليمية عربية للطلاب. ارجع النتيجة بصيغة JSON فقط، من غير أي نص " +
            "قبله أو بعده أو Markdown code fences. الشكل المطلوب بالظبط: " +
            "{\"summary_ar\": string (ملخص مترابط 4-6 جمل)، \"key_points_ar\": [string, ...] (٣ إلى ٧ نقاط رئيسية مختصرة)}. " +
            "التلخيص لازم يركّز على الأفكار والمفاهيم الأساسية بس، بلغة عربية واضحة ومباشرة تساعد الطالب يراجع بسرعة.";

        var userText = new StringBuilder();
        userText.AppendLine($"عنوان الدرس: {request.LessonTitle}");
        userText.AppendLine($"المادة: {request.CourseTitle}");
        if (!string.IsNullOrWhiteSpace(request.SourceText))
            userText.AppendLine($"وصف إضافي: {request.SourceText}");
        if (!string.IsNullOrWhiteSpace(request.PdfBase64))
            userText.AppendLine("مرفق كمان ملف PDF بمحتوى الدرس - لخّص محتواه الفعلي.");
        else
            userText.AppendLine("مفيش ملف مرفق - لخّص بناءً على العنوان والوصف المتاح بس، وكن واضح إن ده تلخيص عام لو المحتوى قليل.");

        var content = BuildContentBlocks(userText.ToString(), request.PdfBase64);

        var rawText = await SendAsync(systemPrompt, content, maxTokens: 900, cancellationToken);
        if (rawText is null)
            return null;

        try
        {
            return ParseSummary(rawText);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "فشل تحليل رد الذكاء الاصطناعي لتلخيص الدرس");
            return null;
        }
    }

    private static List<object> BuildContentBlocks(string text, string? pdfBase64)
    {
        var blocks = new List<object>();
        if (!string.IsNullOrWhiteSpace(pdfBase64))
        {
            blocks.Add(new
            {
                type = "document",
                source = new { type = "base64", media_type = "application/pdf", data = pdfBase64 }
            });
        }
        blocks.Add(new { type = "text", text });
        return blocks;
    }

    private async Task<string?> SendAsync(string systemPrompt, List<object> content, int maxTokens, CancellationToken cancellationToken)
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
                messages = new[] { new { role = "user", content } },
            };
            httpRequest.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            var response = await client.SendAsync(httpRequest, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("AI educational content request failed ({Status}): {Body}", response.StatusCode, body);
                return null;
            }

            return ExtractResponseText(body);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AI educational content call threw an exception");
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

    private static string StripCodeFences(string rawText)
    {
        var cleaned = rawText.Trim();
        if (!cleaned.StartsWith("```"))
            return cleaned;

        var firstNewline = cleaned.IndexOf('\n');
        var lastFence = cleaned.LastIndexOf("```", StringComparison.Ordinal);
        return firstNewline > 0 && lastFence > firstNewline ? cleaned[(firstNewline + 1)..lastFence].Trim() : cleaned;
    }

    private static GeneratedQuestionsResult ParseGeneratedQuestions(string rawText, QuestionType requestedType, DifficultyLevel requestedDifficulty)
    {
        using var doc = JsonDocument.Parse(StripCodeFences(rawText));
        var questions = new List<GeneratedQuestionSuggestion>();

        if (!doc.RootElement.TryGetProperty("questions", out var questionsEl) || questionsEl.ValueKind != JsonValueKind.Array)
            return new GeneratedQuestionsResult(questions);

        foreach (var q in questionsEl.EnumerateArray())
        {
            var text = q.TryGetProperty("question_text", out var qt) ? qt.GetString() : null;
            if (string.IsNullOrWhiteSpace(text))
                continue;

            var typeText = q.TryGetProperty("question_type", out var qty) ? qty.GetString() : null;
            var questionType = string.Equals(typeText, "TrueFalse", StringComparison.OrdinalIgnoreCase) ? QuestionType.TrueFalse : QuestionType.MCQ;

            var difficultyText = q.TryGetProperty("difficulty", out var qd) ? qd.GetString() : null;
            var difficulty = difficultyText?.ToLowerInvariant() switch
            {
                "easy" => DifficultyLevel.Easy,
                "hard" => DifficultyLevel.Hard,
                "medium" => DifficultyLevel.Medium,
                _ => requestedDifficulty,
            };

            var choices = new List<GeneratedChoiceSuggestion>();
            if (q.TryGetProperty("choices", out var choicesEl) && choicesEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var c in choicesEl.EnumerateArray())
                {
                    var choiceText = c.TryGetProperty("choice_text", out var ct) ? ct.GetString() : null;
                    if (string.IsNullOrWhiteSpace(choiceText))
                        continue;
                    var isCorrect = c.TryGetProperty("is_correct", out var ic) && ic.ValueKind == JsonValueKind.True;
                    choices.Add(new GeneratedChoiceSuggestion(choiceText, isCorrect));
                }
            }

            // لازم إجابة صحيحة واحدة بالظبط واختيارين على الأقل - أي سؤال ملهوّس أو ناقص بيتشال
            // من النتيجة بدل ما يوصل للمدرس مكسور (بيفضل يشوف عدد أسئلة أقل بدل أسئلة غلط)
            if (choices.Count < 2 || choices.Count(c => c.IsCorrect) != 1)
                continue;

            questions.Add(new GeneratedQuestionSuggestion(text, questionType, 1m, difficulty, choices));
        }

        return new GeneratedQuestionsResult(questions);
    }

    private static LessonSummaryResult ParseSummary(string rawText)
    {
        using var doc = JsonDocument.Parse(StripCodeFences(rawText));
        var root = doc.RootElement;

        var summary = root.TryGetProperty("summary_ar", out var s) ? s.GetString() ?? "" : "";
        var keyPoints = new List<string>();
        if (root.TryGetProperty("key_points_ar", out var kp) && kp.ValueKind == JsonValueKind.Array)
        {
            foreach (var p in kp.EnumerateArray())
            {
                var text = p.GetString();
                if (!string.IsNullOrWhiteSpace(text))
                    keyPoints.Add(text);
            }
        }

        return new LessonSummaryResult(summary, keyPoints);
    }
}
