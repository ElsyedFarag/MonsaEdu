namespace MonsaEdu.Infrastructure.Ai;

// إعدادات المساعد الدراسي (محادثة + خطة مذاكرة) - بتتقرأ من قسم "StudyAssistantAi" في
// appsettings.json، معطّلة افتراضيًا زي كل تكاملات الذكاء الاصطناعي التانية في المشروع
public class StudyAssistantAiSettings
{
    public bool Enabled { get; set; }
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "claude-sonnet-5";
    public int TimeoutSeconds { get; set; } = 30;

    // أقصى عدد رسائل سابقة من سجل المحادثة (اللي بيبعته الفرونت إند) بنبعتها فعليًا للنموذج -
    // حماية بسيطة من إساءة استخدام حد يبعت سجل ضخم مصطنع في كل طلب (تكلفة/Timeout)
    public int MaxHistoryTurns { get; set; } = 20;
}
