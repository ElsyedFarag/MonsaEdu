namespace MonsaEdu.Infrastructure.Ai;

// إعدادات ميزتي توليد الأسئلة والتلخيص - بتتقرأ من قسم "EducationalContentAi" في appsettings.json،
// معطّلة افتراضيًا زي كل تكاملات الذكاء الاصطناعي التانية في المشروع (راجع EssayGradingAiSettings)
public class EducationalContentAiSettings
{
    public bool Enabled { get; set; }
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "claude-sonnet-5";
    public int TimeoutSeconds { get; set; } = 45;
}
