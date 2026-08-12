using MonsaEdu.Domain.Common;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Domain.Entities;

public class SubscriptionPlan : BaseEntity
{
    public string Name { get; set; } = null!; // شهري / 3 أشهر / 6 أشهر / سنوي
    public int DurationMonths { get; set; }
}

public class Coupon : BaseEntity
{
    public string Code { get; set; } = null!;
    public DiscountType DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
    public int? CourseId { get; set; }
    public Course? Course { get; set; }
    public int? MaxUsage { get; set; }
    public int UsedCount { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public bool IsActive { get; set; } = true;

    // Concurrency Token لحماية UsedCount من سباق تزامن (Race Condition) لو وصلت أكتر من عملية
    // دفع بتستخدم نفس الكوبون في نفس اللحظة وهو قريب من MaxUsage - نفس مبدأ Teacher/Student.RowVersion
    public byte[] RowVersion { get; set; } = null!;
}

public class Payment : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public string? TransactionRef { get; set; }
    public int? CouponId { get; set; }
    public Coupon? Coupon { get; set; }
    public Invoice? Invoice { get; set; }

    // Concurrency Token: بيمنع نداءين متزامنين لـ ConfirmPaymentCommand (زي إعادة محاولة الـ webhook
    // من بوابة الدفع) من إن الاتنين يعدّوا فحص Status==Pending قبل ما أي واحد يحفظ - EF Core بيرفض
    // ثاني SaveChangesAsync لو الصف اتغيّر من ساعة ما اتقرا، فيتضمن تفعيل الاشتراك/إضافة الأرباح مرة واحدة بس.
    public byte[] RowVersion { get; set; } = null!;

    // بيحملوا سياق العملية (لأي مادة وأي باقة) بين لحظة InitiatePayment ولحظة ConfirmPayment (Webhook)
    public int? CourseId { get; set; }
    public Course? Course { get; set; }
    public int? PlanId { get; set; }
    public SubscriptionPlan? Plan { get; set; }

    // تعبّى بس لما Status == Refunded (راجع RefundPaymentCommand)
    public DateTime? RefundedAt { get; set; }
    public string? RefundReason { get; set; }

    // مبلغ نصيب المدرس (بالجنيه) اللي اتضاف فعليًا لمحفظته وقت ConfirmPaymentCommand، محسوب وقتها
    // من نسبة SystemSettings الحالية في نفس لحظة الدفع (راجع PlatformSettingKeys). بنسجّلها هنا
    // (Snapshot) بدل ما نعيد حسابها وقت RefundPaymentCommand، عشان لو الأدمن غيّر النسبة بعد كده
    // (من 70% لـ 60% مثلاً)، الاسترجاع يفضل يسحب بالظبط نفس المبلغ اللي اتضاف مش المبلغ بالنسبة
    // الجديدة. null بس للدفعات القديمة اللي اتعملت قبل إضافة العمود ده (راجع الـ fallback في RefundPaymentCommand)
    public decimal? TeacherRevenueShareAmount { get; set; }

    // ===== نظام الإحالة (Referral) - راجع InitiatePaymentCommand/ConfirmPaymentCommand/RefundPaymentCommand =====
    // مبلغ رصيد محفظة الإحالة (Student.WalletBalance) اللي اتخصم فعليًا في العملية دي (لو استخدمه
    // الطالب كخصم عند الدفع). بيتحجز فورًا وقت InitiatePayment، وبيترجع لمحفظة الطالب تلقائيًا لو
    // العملية فشلت أو اتلغت لاحقًا (راجع نفس الـ Handlers).
    public decimal ReferralCreditUsed { get; set; }

    // خصم الترحيب التلقائي (نسبة مئوية من إعدادات Referral) اللي اتطبّق على أول عملية دفع لمستخدم
    // اتسجّل بكود إحالة - بيتفعّل تلقائيًا (بدون كوبون) لو الطالب لسه معندوش أي دفعة ناجحة سابقة
    public decimal ReferralDiscountAmount { get; set; }
}

public class Invoice : BaseEntity
{
    public int PaymentId { get; set; }
    public Payment Payment { get; set; } = null!;
    public string InvoiceNumber { get; set; } = null!;
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
}

public class Subscription : BaseEntity
{
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public int PlanId { get; set; }
    public SubscriptionPlan Plan { get; set; } = null!;
    public int? PaymentId { get; set; }
    public Payment? Payment { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;
}

public class WithdrawRequest : BaseEntity
{
    public int TeacherId { get; set; }
    public Teacher Teacher { get; set; } = null!;
    public decimal Amount { get; set; }
    public string? Method { get; set; }
    public string? AccountDetails { get; set; }
    public WithdrawStatus Status { get; set; } = WithdrawStatus.Pending;
    public DateTime? ProcessedAt { get; set; }
}
