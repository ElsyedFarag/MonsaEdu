using MonsaEdu.Domain.Common;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Domain.Entities;

public class Teacher : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string? Bio { get; set; }
    public bool IsApproved { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public decimal WalletBalance { get; set; }
    public decimal TotalEarnings { get; set; }

    // Concurrency Token: بيمنع تحديثين متزامنين لرصيد المحفظة (زي طلبي سحب في نفس اللحظة) من إن
    // الاتنين يعدّوا فحص الرصيد قبل ما أي واحد يحفظ التعديل - EF Core بيرفض ثاني SaveChangesAsync
    // بـ DbUpdateConcurrencyException لو الصف اتغيّر من حد تاني من ساعة ما اتقرا (راجع RequestWithdrawCommand).
    public byte[] RowVersion { get; set; } = null!;

    public ICollection<Course> Courses { get; set; } = new List<Course>();
}

public class Student : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int GradeId { get; set; }
    public Grade Grade { get; set; } = null!;

    // كود إحالة فريد بيتولّد تلقائيًا لكل طالب وقت التسجيل (راجع ReferralCodeGenerator/RegisterCommand) -
    // بيشاركه الطالب مع أصحابه؛ لو حد جديد سجّل بيه بيتربط له سجل Referral (راجع كيان Referral تحت)
    public string ReferralCode { get; set; } = null!;

    // رصيد مكافآت الإحالة (منفصل تمامًا عن محفظة أرباح المدرس) - بيتضاف تلقائيًا لما حد اتحال منه
    // يعمل أول عملية دفع ناجحة (راجع ConfirmPaymentCommand)، وقابل للاستخدام كخصم فعلي عند
    // الدفع (راجع InitiatePaymentCommand: UseWalletCredit) - مش قابل للسحب نقدًا حاليًا، استخدام داخلي بس
    public decimal WalletBalance { get; set; }

    // Concurrency Token: بيمنع نداءين متزامنين (مثلًا استخدام رصيد المحفظة في عملية دفع + مكافأة إحالة
    // بتوصل في نفس اللحظة) من التعارض على نفس الرصيد - نفس مبدأ Teacher.RowVersion بالظبط
    public byte[] RowVersion { get; set; } = null!;

    // نظام التحفيز (Gamification): إجمالي نقاط الطالب - قيمة مُجمّعة (denormalized) بتتحدّث تلقائيًا
    // مع كل PointTransaction جديد (راجع GamificationService.AwardPointsAsync) عشان لوحة الصدارة
    // (Leaderboard) تقدر ترتّب/تفلتر آلاف الطلاب بسرعة (ORDER BY TotalPoints) من غير ما تحتاج
    // تجمع (SUM) جدول المعاملات كامل في كل طلب - نفس فكرة Teacher.TotalEarnings بالظبط
    public int TotalPoints { get; set; }

    public ICollection<ParentStudentLink> ParentLinks { get; set; } = new List<ParentStudentLink>();
    public ICollection<Referral> ReferralsMade { get; set; } = new List<Referral>();
}

public class Parent : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public ICollection<ParentStudentLink> StudentLinks { get; set; } = new List<ParentStudentLink>();
}

public class ParentStudentLink : BaseEntity
{
    public int ParentId { get; set; }
    public Parent Parent { get; set; } = null!;
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public LinkStatus Status { get; set; } = LinkStatus.Pending;
    public string? ActivationCode { get; set; }
}
