using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Infrastructure.Persistence.Configurations;

public class QuestionBankConfiguration : IEntityTypeConfiguration<QuestionBank>
{
    public void Configure(EntityTypeBuilder<QuestionBank> builder)
    {
        builder.Property(q => q.Marks).HasColumnType("numeric(6,2)");
        builder.HasIndex(q => new { q.TeacherId, q.SubjectId });

        builder.HasOne(q => q.Teacher).WithMany().HasForeignKey(q => q.TeacherId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(q => q.Subject).WithMany().HasForeignKey(q => q.SubjectId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class QuestionChoiceConfiguration : IEntityTypeConfiguration<QuestionChoice>
{
    public void Configure(EntityTypeBuilder<QuestionChoice> builder)
    {
        builder.HasOne(c => c.Question).WithMany(q => q.Choices).HasForeignKey(c => c.QuestionId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ExamAnswerConfiguration : IEntityTypeConfiguration<ExamAnswer>
{
    public void Configure(EntityTypeBuilder<ExamAnswer> builder)
    {
        builder.Property(a => a.ObtainedMarks).HasColumnType("numeric(6,2)");
        // حماية إضافية على مستوى قاعدة البيانات (Defense in Depth): منع وجود أكتر من إجابة لنفس
        // السؤال في نفس المحاولة، حتى لو حصل خلل في منطق التطبيق مستقبلًا وسمح بتكرار غير مقصود
        builder.HasIndex(a => new { a.ExamAttemptId, a.QuestionId }).IsUnique();
        builder.HasOne(a => a.ExamAttempt).WithMany(at => at.Answers).HasForeignKey(a => a.ExamAttemptId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(a => a.Question).WithMany().HasForeignKey(a => a.QuestionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(a => a.SelectedChoice).WithMany().HasForeignKey(a => a.SelectedChoiceId).OnDelete(DeleteBehavior.Restrict);
    }
}
