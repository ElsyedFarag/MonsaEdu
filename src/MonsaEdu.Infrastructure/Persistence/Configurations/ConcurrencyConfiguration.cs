using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Infrastructure.Persistence.Configurations;

// إعدادات الـ Concurrency Token (RowVersion) على الكيانات المالية اللي بتتحدّث بعمليات
// "افحص القيمة ثم عدّلها" (check-then-act) - عشان نمنع نتيجة سباق لو حصل نداءين متزامنين
// (طلبي سحب في نفس اللحظة، أو webhook دفع اتنادى مرتين). راجع RequestWithdrawCommand
// و ConfirmPaymentCommand لتفاصيل التعامل مع DbUpdateConcurrencyException.
public class TeacherConcurrencyConfiguration : IEntityTypeConfiguration<Teacher>
{
    public void Configure(EntityTypeBuilder<Teacher> builder)
    {
        builder.Property(t => t.RowVersion).IsRowVersion();
    }
}

public class PaymentConcurrencyConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.Property(p => p.RowVersion).IsRowVersion();
    }
}

// نفس المبدأ لرصيد محفظة الإحالة بتاع الطالب (Student.WalletBalance) - بيتحدّث من أكتر من مكان
// (مكافأة إحالة جديدة في ConfirmPaymentCommand، استخدامه كخصم في InitiatePaymentCommand، إرجاعه
// عند فشل/استرجاع دفعة) فمحتاج حماية من نفس نوع التسابق (Race Condition) اللي بتحمي منها محفظة المدرس
public class StudentConcurrencyConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.Property(s => s.RowVersion).IsRowVersion();
    }
}

// نفس المبدأ لعدّاد استخدام الكوبون (Coupon.UsedCount) - بيتفحص في InitiatePaymentCommand وبيتزوّد
// في ConfirmPaymentCommand، فمحتاج حماية من نفس نوع السباق لو أكتر من عملية دفع بتستخدم نفس
// الكوبون قريب من حد الاستخدام الأقصى (MaxUsage) في نفس اللحظة
public class CouponConcurrencyConfiguration : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> builder)
    {
        builder.Property(c => c.RowVersion).IsRowVersion();
    }
}
