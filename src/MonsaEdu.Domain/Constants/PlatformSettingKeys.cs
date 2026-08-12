namespace MonsaEdu.Domain.Constants;

// مفاتيح جدول SystemSettings (Key/Value عام، راجع SystemEntities.cs) اللي بيتم قراءتها/تعديلها
// فعليًا في المشروع - مركزّة هنا (نفس فكرة PermissionCodes) عشان أي حد يقرأ أو يعدّل قيمة منها
// (سواء من GetPlatformSettingsQuery/UpdatePlatformSettingsCommand بتوع الإدارة، أو أي Handler
// تاني محتاج القيمة زي ConfirmPaymentCommand) يستخدم نفس اسم المفتاح والقيمة الافتراضية بالظبط،
// من غير تكرار "Magic Strings" في أكتر من مكان.
public static class PlatformSettingKeys
{
    // نسبة أتعاب المدرس (٪) من قيمة كل اشتراك ناجح - (100 - القيمة دي) هو نصيب المنصة.
    // قابلة للتعديل من لوحة تحكم الأدمن (تبويب الإعدادات > المدفوعات) - راجع ConfirmPaymentCommand
    public const string TeacherRevenueSharePercentage = "TeacherRevenueSharePercentage";
    public const decimal DefaultTeacherRevenueSharePercentage = 70m;

    // مفتاح إيقاف/تشغيل إضافي لميزات الذكاء الاصطناعي المتقدمة (بند 3.14 في وثيقة المتطلبات)
    // من لوحة تحكم الأدمن - مستقل عن appsettings.json (EducationalContentAi/StudyAssistantAi:Enabled
    // اللي بيتحكم في مفتاح الـ API نفسه). الميزة الفعلية بتشتغل بس لو الاتنين "شغّالين" مع بعض:
    // appsettings.json فيه مفتاح API صالح، وده مفعّل من الأدمن. القيمة الافتراضية "true" (يعني
    // الأدمن مبيقفلش حاجة بشكل افتراضي - appsettings.json هو اللي بيتحكم فعليًا لحد ما الأدمن
    // يدخل يقفلها بنفسه صراحةً)
    public const string EducationalContentAiEnabled = "EducationalContentAiEnabled";
    public const string StudyAssistantAiEnabled = "StudyAssistantAiEnabled";
    public const bool DefaultAiFeatureEnabled = true;
}
