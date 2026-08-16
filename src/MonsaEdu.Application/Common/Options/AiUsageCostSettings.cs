using MonsaEdu.Domain.Constants;

namespace MonsaEdu.Application.Common.Options;

// أسعار تقديرية لكل استدعاء ناجح لكل ميزة ذكاء اصطناعي - مش تكلفة فعلية دقيقة (محتاجة تتبّع
// Tokens الفعلي من رد كل استدعاء، وده تغيير أوسع على واجهات IEducationalContentAiClient/
// IStudyAssistantAiClient الحالية)، لكنها كافية لإعطاء الأدمن مؤشر تقديري معقول لمتابعة التكلفة
// قبل ما الفاتورة توصله بالمفاجأة (راجع GetAiUsageSummaryQuery). الأدمن يقدر يعدّل الأرقام دي في
// appsettings.json بعد ما يشوف متوسط تكلفة استدعاءاته الفعلية من فاتورة Anthropic بعد فترة استخدام حقيقي.
//
// ⚠️ عايشة في Application (مش Infrastructure) عمدًا رغم إنها "إعدادات" - عشان GetAiUsageSummaryQuery
// (Handler في نفس الطبقة) يقدر يستخدمها من غير ما يكسر اتجاه الاعتماديات في Clean Architecture
// (Application میقدرش يعتمد على Infrastructure). التسجيل الفعلي للقيم من appsettings.json
// بيتم في Infrastructure/DependencyInjection.cs زي أي IOptions تاني - مفيش تعارض.
public class AiUsageCostSettings
{
    public decimal GenerateExamQuestionsCostUsd { get; set; } = 0.02m;
    public decimal SummarizeLessonCostUsd { get; set; } = 0.015m;
    public decimal StudyAssistantChatCostUsd { get; set; } = 0.005m;
    public decimal StudyPlanCostUsd { get; set; } = 0.008m;

    public decimal GetCostForFeature(string featureKey) => featureKey switch
    {
        AiUsageFeatureKeys.GenerateExamQuestions => GenerateExamQuestionsCostUsd,
        AiUsageFeatureKeys.SummarizeLesson => SummarizeLessonCostUsd,
        AiUsageFeatureKeys.StudyAssistantChat => StudyAssistantChatCostUsd,
        AiUsageFeatureKeys.StudyPlan => StudyPlanCostUsd,
        _ => 0m,
    };
}
