namespace MonsaEdu.Domain.Constants;

// نفس فكرة PermissionCodes/PlatformSettingKeys - تجميع مفاتيح ميزات الذكاء الاصطناعي في مكان
// واحد بدل ما كل Handler يكتب النص بنفسه (وممكن يغلط في الإملاء فيبقى مفتاح تاني بالغلط في
// تقارير سجل الاستخدام - راجع AiUsageLog وGetAiUsageSummaryQuery)
public static class AiUsageFeatureKeys
{
    public const string GenerateExamQuestions = "GenerateExamQuestions";
    public const string SummarizeLesson = "SummarizeLesson";
    public const string StudyAssistantChat = "StudyAssistantChat";
    public const string StudyPlan = "StudyPlan";

    public static readonly string[] All =
    [
        GenerateExamQuestions, SummarizeLesson, StudyAssistantChat, StudyPlan,
    ];
}
