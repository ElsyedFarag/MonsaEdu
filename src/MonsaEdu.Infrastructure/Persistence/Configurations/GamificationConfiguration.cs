using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Infrastructure.Persistence.Configurations;

public class PointTransactionConfiguration : IEntityTypeConfiguration<PointTransaction>
{
    public void Configure(EntityTypeBuilder<PointTransaction> builder)
    {
        builder.Property(p => p.ReferenceType).HasMaxLength(50);

        // بيسرّع فحص التكرار في GamificationService.AwardPointsAsync (StudentId + Reason +
        // ReferenceType + ReferenceId) وكمان فحص عدد مرات كل سبب لحساب استحقاق الشارات
        builder.HasIndex(p => new { p.StudentId, p.Reason, p.ReferenceType, p.ReferenceId });

        builder.HasOne(p => p.Student).WithMany()
            .HasForeignKey(p => p.StudentId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class BadgeConfiguration : IEntityTypeConfiguration<Badge>
{
    public void Configure(EntityTypeBuilder<Badge> builder)
    {
        builder.Property(b => b.Code).HasMaxLength(50).IsRequired();
        builder.Property(b => b.NameAr).HasMaxLength(100).IsRequired();
        builder.Property(b => b.DescriptionAr).HasMaxLength(300).IsRequired();
        builder.Property(b => b.IconEmoji).HasMaxLength(10);

        builder.HasIndex(b => b.Code).IsUnique();
    }
}

public class StudentBadgeConfiguration : IEntityTypeConfiguration<StudentBadge>
{
    public void Configure(EntityTypeBuilder<StudentBadge> builder)
    {
        // شارة واحدة بس لكل (طالب، نوع شارة) - بيمنع GamificationService من منح نفس الشارة
        // مرتين حتى لو حصل Race نظريًا بين نداءين متزامنين لـ AwardPointsAsync لنفس الطالب
        builder.HasIndex(sb => new { sb.StudentId, sb.BadgeId }).IsUnique();

        builder.HasOne(sb => sb.Student).WithMany()
            .HasForeignKey(sb => sb.StudentId).OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(sb => sb.Badge).WithMany(b => b.StudentBadges)
            .HasForeignKey(sb => sb.BadgeId).OnDelete(DeleteBehavior.Cascade);
    }
}
