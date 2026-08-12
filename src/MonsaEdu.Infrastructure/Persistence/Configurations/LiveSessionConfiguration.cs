using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Infrastructure.Persistence.Configurations;

public class LiveSessionConfiguration : IEntityTypeConfiguration<LiveSession>
{
    public void Configure(EntityTypeBuilder<LiveSession> builder)
    {
        builder.Property(s => s.Title).HasMaxLength(200).IsRequired();
        builder.HasOne(s => s.Course).WithMany(c => c.LiveSessions).HasForeignKey(s => s.CourseId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(s => s.Teacher).WithMany().HasForeignKey(s => s.TeacherId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class LiveSessionAttendanceConfiguration : IEntityTypeConfiguration<LiveSessionAttendance>
{
    public void Configure(EntityTypeBuilder<LiveSessionAttendance> builder)
    {
        builder.HasIndex(a => new { a.LiveSessionId, a.StudentId }).IsUnique();
        builder.HasOne(a => a.LiveSession).WithMany(s => s.Attendances).HasForeignKey(a => a.LiveSessionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(a => a.Student).WithMany().HasForeignKey(a => a.StudentId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class AttendanceConfiguration : IEntityTypeConfiguration<Attendance>
{
    public void Configure(EntityTypeBuilder<Attendance> builder)
    {
        builder.HasOne(a => a.Student).WithMany().HasForeignKey(a => a.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.LiveSession).WithMany().HasForeignKey(a => a.LiveSessionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(a => new { a.LiveSessionId, a.StudentId });
    }
}
