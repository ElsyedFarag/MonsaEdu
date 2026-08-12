using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Infrastructure.Persistence.Configurations;

public class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        // تقييم واحد بس لكل طالب لكل مادة (التعديل بيتم بتحديث نفس السطر، مش بإضافة سطر جديد).
        // الفهرس مفلتر (WHERE IsDeleted = 0) عشان لو الطالب حذف تقييمه (حذف ناعم - راجع BaseEntity)،
        // يقدر يكتب تقييم جديد تاني من غير ما يتعارض مع السطر القديم اللي لسه موجود في الجدول فعليًا
        builder.HasIndex(r => new { r.StudentId, r.CourseId }).IsUnique().HasFilter("[IsDeleted] = 0");
        builder.Property(r => r.Comment).HasMaxLength(1000);

        builder.HasOne(r => r.Student).WithMany()
            .HasForeignKey(r => r.StudentId).OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.Course).WithMany(c => c.Reviews)
            .HasForeignKey(r => r.CourseId).OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(r => r.Teacher).WithMany()
            .HasForeignKey(r => r.TeacherId).OnDelete(DeleteBehavior.Restrict);
    }
}
