namespace MonsaEdu.Application.Common.Helpers;

// القرار المركزي الوحيد لـ "مين لازم يعمل مصادقة ثنائية؟" - أي كود تاني (Login/Verify/Enable/
// Disable/Status) لازم يستخدم الكلاس ده بدل ما يكرر قائمة الأدوار بنفسه، عشان لو الإدارة قررت
// تضيف دور جديد إلزامي 2FA يكفي نعدّل هنا بس
public static class TwoFactorPolicy
{
    // المصادقة الثنائية اختيارية لكل الحسابات حاليًا (مفيش أدوار إلزامية) - أي مستخدم بيفعّلها
    // بنفسه من إعدادات حسابه لو حابب (TwoFactorEnabled)، ومفيش دور مُجبَر عليها. لو الإدارة
    // احتاجت ترجّع أدوار إلزامية لاحقًا (زي Admin/SuperAdmin/Teacher) يكفي تضيفهم هنا بس
    private static readonly HashSet<string> MandatoryRoles = new(StringComparer.OrdinalIgnoreCase);

    public static bool IsMandatoryForRoles(IEnumerable<string> roleNames) => roleNames.Any(MandatoryRoles.Contains);

    // القرار النهائي: إلزامي بحكم الدور (مفيش حاليًا)، أو المستخدم فعّله بنفسه اختياريًا
    public static bool IsRequired(IEnumerable<string> roleNames, bool userPreferenceEnabled)
        => IsMandatoryForRoles(roleNames) || userPreferenceEnabled;
}
