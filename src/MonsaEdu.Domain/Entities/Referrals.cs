using MonsaEdu.Domain.Common;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Domain.Entities;

// سجل إحالة واحد = مستخدم جديد سجّل بكود إحالة طالب موجود بالفعل. بيتنشئ Pending وقت التسجيل
// مباشرة (راجع RegisterCommand)، وبيتحول Rewarded تلقائيًا أول ما "المُحال" يعمل أول عملية دفع
// ناجحة في حياته (راجع ConfirmPaymentCommand) - يعني مفيش مكافأة لمجرد التسجيل، لازم اشتراك فعلي
// حقيقي، عشان نمنع إساءة استخدام النظام بحسابات وهمية.
public class Referral : BaseEntity
{
    public int ReferrerStudentId { get; set; }
    public Student ReferrerStudent { get; set; } = null!;

    // بنخزن UserId مش StudentId مباشرة، لأن وقت إنشاء السجل (RegisterCommand) الطالب لسه بيتنشئ
    // في نفس المعاملة - وبما إن مستخدم بيقدر يبقى طالب بس فعليًا هنا، الاستعلام عن طريق UserId كافي
    public int ReferredUserId { get; set; }
    public User ReferredUser { get; set; } = null!;

    // نسخة من الكود وقت الاستخدام - لو الطالب المُحيل غيّر كوده لاحقًا (مش مدعوم حاليًا لكن للتوثيق التاريخي)
    public string ReferralCodeUsed { get; set; } = null!;

    public ReferralStatus Status { get; set; } = ReferralStatus.Pending;
    public DateTime? RewardedAt { get; set; }

    // أول عملية دفع ناجحة للمُحال هي اللي فعّلت المكافأة - محتاجينها لو الإدارة عملت Refund
    // لنفس الدفعة دي لاحقًا (لازم نلغي المكافأة ونرجّع الحالة لـ Pending تاني - راجع RefundPaymentCommand)
    public int? TriggeringPaymentId { get; set; }
    public Payment? TriggeringPayment { get; set; }

    // المبلغ الفعلي اللي اتضاف لمحفظة المُحيل وقت المكافأة - بنخزنه هنا (مش بس نعتمد على إعدادات
    // النظام الحالية) عشان لو الإعدادات اتغيّرت لاحقًا، السجلات القديمة تفضل تعكس المبلغ الحقيقي اللي اتحول فعلاً
    public decimal? RewardAmount { get; set; }
}
