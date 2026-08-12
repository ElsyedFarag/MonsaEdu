using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasIndex(u => u.Email).IsUnique();
        builder.HasIndex(u => u.Phone).IsUnique();
        builder.Property(u => u.FullName).HasMaxLength(150).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(150);
        builder.Property(u => u.Phone).HasMaxLength(20);

        builder.HasOne(u => u.Governorate).WithMany().HasForeignKey(u => u.GovernorateId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(u => u.Center).WithMany().HasForeignKey(u => u.CenterId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class UserRoleConfiguration : IEntityTypeConfiguration<UserRole>
{
    public void Configure(EntityTypeBuilder<UserRole> builder)
    {
        builder.HasKey(ur => new { ur.UserId, ur.RoleId });
        builder.HasOne(ur => ur.User).WithMany(u => u.UserRoles).HasForeignKey(ur => ur.UserId);
        builder.HasOne(ur => ur.Role).WithMany(r => r.UserRoles).HasForeignKey(ur => ur.RoleId);
    }
}

public class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.HasKey(rp => new { rp.RoleId, rp.PermissionId });
    }
}

public class TeacherConfiguration : IEntityTypeConfiguration<Teacher>
{
    public void Configure(EntityTypeBuilder<Teacher> builder)
    {
        builder.HasIndex(t => t.UserId).IsUnique();
        builder.Property(t => t.WalletBalance).HasColumnType("numeric(12,2)");
        builder.Property(t => t.TotalEarnings).HasColumnType("numeric(12,2)");
    }
}

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.HasIndex(s => s.UserId).IsUnique();
    }
}

public class ParentConfiguration : IEntityTypeConfiguration<Parent>
{
    public void Configure(EntityTypeBuilder<Parent> builder)
    {
        builder.HasIndex(p => p.UserId).IsUnique();
    }
}

public class ParentStudentLinkConfiguration : IEntityTypeConfiguration<ParentStudentLink>
{
    public void Configure(EntityTypeBuilder<ParentStudentLink> builder)
    {
        builder.HasIndex(l => new { l.ParentId, l.StudentId }).IsUnique();
        builder.HasOne(l => l.Parent).WithMany(p => p.StudentLinks).HasForeignKey(l => l.ParentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(l => l.Student).WithMany(s => s.ParentLinks).HasForeignKey(l => l.StudentId).OnDelete(DeleteBehavior.Restrict);
    }
}
