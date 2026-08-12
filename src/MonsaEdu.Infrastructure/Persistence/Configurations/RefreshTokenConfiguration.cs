using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Infrastructure.Persistence.Configurations;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.Property(t => t.DeviceInfo).HasMaxLength(300);
        // بنفهرس SessionId عشان استعلامات "الجلسات النشطة"/إلغاء جلسة محددة تفضل سريعة حتى مع
        // تراكم صفوف كتير للمستخدم الواحد (كل تدوير توكن بيضيف صف جديد بنفس SessionId)
        builder.HasIndex(t => t.SessionId);
    }
}
