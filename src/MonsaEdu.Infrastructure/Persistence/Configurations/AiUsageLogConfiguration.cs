using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Infrastructure.Persistence.Configurations;

public class AiUsageLogConfiguration : IEntityTypeConfiguration<AiUsageLog>
{
    public void Configure(EntityTypeBuilder<AiUsageLog> builder)
    {
        builder.Property(a => a.FeatureKey).HasMaxLength(50).IsRequired();
        builder.Property(a => a.UserRole).HasMaxLength(20).IsRequired();

        // الاستعلام الأساسي في لوحة التحكم دايمًا "إجمالي كل ميزة خلال فترة زمنية" - فهرس مركّب
        // بالترتيب ده بالظبط بيخلّي GetAiUsageSummaryQuery (تصفية بالتاريخ + تجميع حسب الميزة) سريع
        builder.HasIndex(a => new { a.FeatureKey, a.CreatedAt });

        // SetNull مش Cascade: لو المستخدم اتحذف، سجل الاستخدام التاريخي (للتقارير/التكلفة) يفضل
        // موجود - إحنا مهتمين بعدد الاستدعاءات الكلي، مش لازم نفقد الإحصائية لمجرد حذف حساب
        builder.HasOne(a => a.User).WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.SetNull);
    }
}
