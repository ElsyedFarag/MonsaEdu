namespace MonsaEdu.Infrastructure.Ai;

// إعدادات خدمة التقييم بالذكاء الاصطناعي - بتتقرأ من قسم "EssayGradingAi" في appsettings.json،
// معطّلة افتراضيًا (Enabled=false) زي بوابة الدفع بالظبط: التصحيح اليدوي هو المسار الأساسي
// دايمًا، والذكاء الاصطناعي إضافة اختيارية لما يتفعّل بمفتاح API حقيقي
public class EssayGradingAiSettings
{
    public bool Enabled { get; set; }
    public string ApiKey { get; set; } = "";

    // راجع أحدث الموديلات المتاحة من أنثروبيك وقت التفعيل الفعلي - قابل للتغيير من الإعدادات
    // من غير أي تعديل كود لو ظهر إصدار أحدث أو احتجنا نغيّر التوازن بين السرعة/الدقة/التكلفة
    public string Model { get; set; } = "claude-sonnet-5";
    public int TimeoutSeconds { get; set; } = 30;
}
