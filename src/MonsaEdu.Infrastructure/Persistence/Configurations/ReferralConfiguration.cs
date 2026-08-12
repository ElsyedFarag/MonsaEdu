using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Infrastructure.Persistence.Configurations;

public class ReferralConfiguration : IEntityTypeConfiguration<Referral>
{
    public void Configure(EntityTypeBuilder<Referral> builder)
    {
        builder.Property(r => r.ReferralCodeUsed).HasMaxLength(20).IsRequired();
        builder.Property(r => r.RewardAmount).HasColumnType("numeric(10,2)");

        // مستخدم واحد ميقدرش يترشّح كـ "مُحال" أكتر من مرة (سجّل حساب واحد بس في الأول) -
        // بيمنع نفس الطالب المُحيل ياخد مكافآت متعددة عن نفس الشخص لو حصل تكرار غير متوقع
        builder.HasIndex(r => r.ReferredUserId).IsUnique();

        builder.HasOne(r => r.ReferrerStudent)
            .WithMany(s => s.ReferralsMade)
            .HasForeignKey(r => r.ReferrerStudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.ReferredUser)
            .WithMany()
            .HasForeignKey(r => r.ReferredUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // اختياري (SetNull) - لو الدفعة المُحفّزة اتحذفت لأي سبب، السجل يفضل موجود لكن من غير ربط
        builder.HasOne(r => r.TriggeringPayment)
            .WithMany()
            .HasForeignKey(r => r.TriggeringPaymentId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

// كود الإحالة الفريد لكل طالب + دقة عمود رصيد محفظة الإحالة
public class StudentReferralConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.Property(s => s.ReferralCode).HasMaxLength(20).IsRequired();
        builder.HasIndex(s => s.ReferralCode).IsUnique();
        builder.Property(s => s.WalletBalance).HasColumnType("numeric(10,2)");
    }
}
