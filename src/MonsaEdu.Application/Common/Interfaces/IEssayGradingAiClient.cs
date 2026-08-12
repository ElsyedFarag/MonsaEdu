namespace MonsaEdu.Application.Common.Interfaces;

// طبقة تجريد لخدمة تقييم الإجابات المقالية بالذكاء الاصطناعي - نفس فكرة IPaymentGatewayClient:
// الـ Application ميعرفش هو تكامل مع أنثروبيك أو أي مزوّد تاني، بس بيطلب "قيّملي الإجابة دي"
// وبيرجعله اقتراح. لو الخدمة مش مفعّلة أو حصل أي خطأ (Timeout، رفض من الـ API...)، بترجع null
// وده مقصود: التقييم بالذكاء الاصطناعي *اختياري ومساعد بس* - أي فشل فيه لازم يرجّع المدرس
// لمسار التصحيح اليدوي العادي من غير ما يوقّف شغله، مش يفشل الطلب كله
public interface IEssayGradingAiClient
{
    bool IsEnabled { get; }

    Task<EssayGradingSuggestion?> SuggestGradeAsync(EssayGradingRequest request, CancellationToken cancellationToken = default);
}

// ModelAnswerOrRubric اختياري: لو المدرس كتب إجابة نموذجية/نقاط تصحيح متوقعة، التقييم بيبقى
// أدق بكتير (الذكاء الاصطناعي عنده معيار واضح يقارن عليه) - لو فاضي، النموذج بيقيّم بناءً على
// فهمه العام لصحة الإجابة بالنسبة لنص السؤال بس
public record EssayGradingRequest(
    string QuestionText,
    string StudentAnswerText,
    decimal MaxMarks,
    string? ModelAnswerOrRubric);

// SuggestedMarks بيتقصّ (Clamp) دايمًا بين 0 و MaxMarks قبل ما يرجع للـ Handler، مهما رجّع
// النموذج - عشان لو غلط أو هلوس برقم خارج النطاق، مينفعش نعرض للمدرس رقم غير منطقي أصلًا
public record EssayGradingSuggestion(
    decimal SuggestedMarks,
    string FeedbackAr,
    string RationaleAr,
    AiGradingConfidence Confidence);

public enum AiGradingConfidence { Low, Medium, High }
