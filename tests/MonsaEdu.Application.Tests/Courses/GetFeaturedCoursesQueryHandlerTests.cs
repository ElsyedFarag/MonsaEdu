using MonsaEdu.Application.Features.Courses.Queries.GetFeaturedCourses;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;
using Xunit;

namespace MonsaEdu.Application.Tests.Courses;

public class GetFeaturedCoursesQueryHandlerTests
{
    private static (Grade grade, Subject subject) SeedGradeAndSubject(MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db)
    {
        var grade = new Grade { Name = "الصف الأول الثانوي", Level = 1 };
        db.Grades.Add(grade);
        var subject = new Subject { Name = "فيزياء", Grade = grade };
        db.Subjects.Add(subject);
        return (grade, subject);
    }

    private static Course SeedCourse(
        MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db,
        Grade grade, Subject subject, string title, bool isPublished, decimal price = 300m)
    {
        var teacherUser = new User { FullName = $"مدرّس {title}", Email = $"{Guid.NewGuid()}@example.com" };
        var teacher = new Teacher { User = teacherUser, IsApproved = true };
        var course = new Course
        {
            Teacher = teacher,
            Subject = subject,
            Grade = grade,
            Title = title,
            Price = price,
            IsPublished = isPublished,
        };
        db.Courses.Add(course);
        return course;
    }

    private static void SeedSubscriptions(MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db, Course course, Grade grade, int count)
    {
        var plan = new SubscriptionPlan { Name = "شهري", DurationMonths = 1 };
        db.SubscriptionPlans.Add(plan);

        for (var i = 0; i < count; i++)
        {
            var studentUser = new User { FullName = $"طالب {Guid.NewGuid()}", Email = $"{Guid.NewGuid()}@example.com" };
            var student = new Student { User = studentUser, Grade = grade, ReferralCode = Guid.NewGuid().ToString("N")[..8] };
            db.Subscriptions.Add(new Subscription
            {
                Student = student,
                Course = course,
                Plan = plan,
                StartDate = DateTime.UtcNow,
                EndDate = DateTime.UtcNow.AddMonths(1),
                Status = SubscriptionStatus.Active,
            });
        }
    }

    [Fact]
    public async Task Handle_يرتب_المواد_تنازليًا_بعدد_الاشتراكات_الكلي()
    {
        using var db = TestDbContextFactory.Create();
        var (grade, subject) = SeedGradeAndSubject(db);

        var popular = SeedCourse(db, grade, subject, "الأكثر طلبًا", isPublished: true);
        var medium = SeedCourse(db, grade, subject, "طلب متوسط", isPublished: true);
        var least = SeedCourse(db, grade, subject, "أقل طلبًا", isPublished: true);
        await db.SaveChangesAsync();

        SeedSubscriptions(db, popular, grade, count: 5);
        SeedSubscriptions(db, medium, grade, count: 3);
        SeedSubscriptions(db, least, grade, count: 1);
        await db.SaveChangesAsync();

        var handler = new GetFeaturedCoursesQueryHandler(db);
        var result = await handler.Handle(new GetFeaturedCoursesQuery(Count: 10), CancellationToken.None);

        Assert.Equal(3, result.Count);
        Assert.Equal("الأكثر طلبًا", result[0].Title);
        Assert.Equal(5, result[0].SubscribersCount);
        Assert.Equal("طلب متوسط", result[1].Title);
        Assert.Equal("أقل طلبًا", result[2].Title);
    }

    [Fact]
    public async Task Handle_يستبعد_المواد_اللي_مالهاش_أي_اشتراك()
    {
        using var db = TestDbContextFactory.Create();
        var (grade, subject) = SeedGradeAndSubject(db);

        var withSubscribers = SeedCourse(db, grade, subject, "مادة عليها طلاب", isPublished: true);
        var withoutSubscribers = SeedCourse(db, grade, subject, "مادة من غير طلاب", isPublished: true);
        await db.SaveChangesAsync();

        SeedSubscriptions(db, withSubscribers, grade, count: 2);
        await db.SaveChangesAsync();

        var handler = new GetFeaturedCoursesQueryHandler(db);
        var result = await handler.Handle(new GetFeaturedCoursesQuery(), CancellationToken.None);

        Assert.Single(result);
        Assert.Equal("مادة عليها طلاب", result[0].Title);
    }

    [Fact]
    public async Task Handle_يستبعد_المواد_الغير_منشورة_حتى_لو_عندها_اشتراكات()
    {
        using var db = TestDbContextFactory.Create();
        var (grade, subject) = SeedGradeAndSubject(db);

        var unpublished = SeedCourse(db, grade, subject, "مادة تحت المراجعة", isPublished: false);
        await db.SaveChangesAsync();

        SeedSubscriptions(db, unpublished, grade, count: 10);
        await db.SaveChangesAsync();

        var handler = new GetFeaturedCoursesQueryHandler(db);
        var result = await handler.Handle(new GetFeaturedCoursesQuery(), CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Handle_بيحترم_حد_الـCount_المطلوب()
    {
        using var db = TestDbContextFactory.Create();
        var (grade, subject) = SeedGradeAndSubject(db);

        for (var i = 0; i < 5; i++)
        {
            var course = SeedCourse(db, grade, subject, $"مادة {i}", isPublished: true);
            await db.SaveChangesAsync();
            SeedSubscriptions(db, course, grade, count: i + 1);
            await db.SaveChangesAsync();
        }

        var handler = new GetFeaturedCoursesQueryHandler(db);
        var result = await handler.Handle(new GetFeaturedCoursesQuery(Count: 2), CancellationToken.None);

        Assert.Equal(2, result.Count);
    }
}
