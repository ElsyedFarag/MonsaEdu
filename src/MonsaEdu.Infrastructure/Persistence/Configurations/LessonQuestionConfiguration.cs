using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Infrastructure.Persistence.Configurations;

public class LessonQuestionConfiguration : IEntityTypeConfiguration<LessonQuestion>
{
    public void Configure(EntityTypeBuilder<LessonQuestion> builder)
    {
        builder.Property(q => q.Body).HasMaxLength(2000);
        builder.HasIndex(q => q.LessonId);
        builder.HasIndex(q => q.CourseId);
        // فهرس مركّب بيسرّع استعلام "نقاش المادة العام" (LessonId == null && CourseId == x)
        builder.HasIndex(q => new { q.CourseId, q.LessonId });

        // LessonId اختيارية دلوقتي (null = نقاش عام على مستوى المادة) - Cascade هنا بيشتغل
        // بس وقت حذف الدرس فعليًا (نادر، الدرس بينفّذ حذف ناعم عادةً)
        builder.HasOne(q => q.Lesson).WithMany(l => l.Questions)
            .HasForeignKey(q => q.LessonId).OnDelete(DeleteBehavior.Cascade);

        // Restrict عشان مفيش أكتر من مسار Cascade لجدول Courses من نفس الشجرة
        builder.HasOne(q => q.Course).WithMany()
            .HasForeignKey(q => q.CourseId).OnDelete(DeleteBehavior.Restrict);

        // Restrict مش Cascade عشان مفيش أكتر من مسار Cascade لجدول Users من نفس الشجرة
        // (نفس المبدأ الموضّح في MessageConfiguration/ConversationConfiguration)
        builder.HasOne(q => q.User).WithMany()
            .HasForeignKey(q => q.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class LessonQuestionReplyConfiguration : IEntityTypeConfiguration<LessonQuestionReply>
{
    public void Configure(EntityTypeBuilder<LessonQuestionReply> builder)
    {
        builder.Property(r => r.Body).HasMaxLength(2000);
        builder.HasIndex(r => r.LessonQuestionId);

        builder.HasOne(r => r.LessonQuestion).WithMany(q => q.Replies)
            .HasForeignKey(r => r.LessonQuestionId).OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.User).WithMany()
            .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class LessonQuestionUpvoteConfiguration : IEntityTypeConfiguration<LessonQuestionUpvote>
{
    public void Configure(EntityTypeBuilder<LessonQuestionUpvote> builder)
    {
        // Unique index بيمنع نفس المستخدم يصوّت مرتين على نفس السؤال (بديل عن SELECT قبل INSERT)
        builder.HasIndex(v => new { v.LessonQuestionId, v.UserId }).IsUnique();

        builder.HasOne(v => v.LessonQuestion).WithMany(q => q.Upvotes)
            .HasForeignKey(v => v.LessonQuestionId).OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(v => v.User).WithMany()
            .HasForeignKey(v => v.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class LessonQuestionReplyUpvoteConfiguration : IEntityTypeConfiguration<LessonQuestionReplyUpvote>
{
    public void Configure(EntityTypeBuilder<LessonQuestionReplyUpvote> builder)
    {
        builder.HasIndex(v => new { v.LessonQuestionReplyId, v.UserId }).IsUnique();

        builder.HasOne(v => v.LessonQuestionReply).WithMany(r => r.Upvotes)
            .HasForeignKey(v => v.LessonQuestionReplyId).OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(v => v.User).WithMany()
            .HasForeignKey(v => v.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
