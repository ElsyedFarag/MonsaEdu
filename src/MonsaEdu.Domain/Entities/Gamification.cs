using MonsaEdu.Domain.Common;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Domain.Entities;

// نظام تحفيز الطلاب (Gamification): نقاط + شارات إنجاز + لوحة صدارة. الهدف رفع معدل الإكمال
// والتفاعل عن طريق ردود فعل فورية ومرئية على أي إنجاز صغير (إكمال درس، النجاح في امتحان، الحضور..)
//
// سطر واحد لكل حدث منح نقاط - سجل تاريخي دائم (بيُستخدم كمان لعرض "سجل نقاطي" للطالب، وكمصدر
// وحيد للحقيقة (Single Source of Truth) لحساب معايير استحقاق الشارات - راجع GamificationService)
public class PointTransaction : BaseEntity
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int Points { get; set; }
    public PointReason Reason { get; set; }

    // نوع + معرّف الكيان اللي سبب منح النقاط (مثلًا "Lesson"/123) - اختياري (بعض الأسباب
    // مفيش كيان مرجعي واحد بيمثلها)، ومستخدم بشكل أساسي لمنع منح نفس النقاط مرتين لنفس الحدث
    // بالظبط (راجع GamificationService.AwardPointsAsync - فحص AnyAsync قبل الإضافة)
    public string? ReferenceType { get; set; }
    public int? ReferenceId { get; set; }
}

// تعريف شارة إنجاز واحدة - قائمة ثابتة نسبيًا بتتزرع في DataSeeder (زي SubscriptionPlan)،
// والإدارة تقدر تفعّل/تعطّل شارة من غير ما تحذفها (عشان الطلاب اللي حصلوا عليها بالفعل يفضل
// سجلهم زي ما هو - راجع IsActive: الشارات المعطّلة بتتوقف عن المنح الجديد بس مش بتتشال من حد حصّلها)
public class Badge : BaseEntity
{
    public string Code { get; set; } = null!;
    public string NameAr { get; set; } = null!;
    public string DescriptionAr { get; set; } = null!;

    // إيموجي بسيط بدل صورة مرفوعة - كافي بصريًا وبيوفّر تعقيد رفع/تخزين ملفات لشارة صغيرة
    public string IconEmoji { get; set; } = "🏅";

    public BadgeCriteriaType CriteriaType { get; set; }
    public int Threshold { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<StudentBadge> StudentBadges { get; set; } = new List<StudentBadge>();
}

// شارة استحقها طالب بعينه - سطر واحد لكل (طالب، شارة)، بيتضاف مرة واحدة بس أول ما يحقق المعيار
// (راجع الفهرس الفريد في BadgeConfiguration)
public class StudentBadge : BaseEntity
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int BadgeId { get; set; }
    public Badge Badge { get; set; } = null!;
    public DateTime EarnedAt { get; set; } = DateTime.UtcNow;
}
