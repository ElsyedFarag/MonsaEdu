using MonsaEdu.Application.Features.Home.Queries.GetPlatformStats;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;
using Xunit;

namespace MonsaEdu.Application.Tests.Home;

public class GetPlatformStatsQueryHandlerTests
{
    private static User NewUser(string label) => new() { FullName = label, Email = $"{Guid.NewGuid()}@example.com" };

    [Fact]
    public async Task Handle_يرجع_عدد_الطلاب_والمواد_المنشورة_والاشتراكات_بشكل_صحيح()
    {
        using var db = TestDbContextFactory.Create();

        var grade = new Grade { Name = "الصف الأول الثانوي", Level = 1 };
        db.Grades.Add(grade);
        var subject = new Subject { Name = "فيزياء", Grade = grade };
        db.Subjects.Add(subject);

        var approvedTeacher = new Teacher { User = NewUser("مدرّس معتمد"), IsApproved = true };
        db.Teachers.Add(approvedTeacher);

        var publishedCourse = new Course
        {
            Teacher = approvedTeacher, Subject = subject, Grade = grade,
            Title = "مادة منشورة", Price = 200, IsPublished = true,
        };
        db.Courses.Add(publishedCourse);

        var student1 = new Student { User = NewUser("طالب 1"), Grade = grade, ReferralCode = "REF001" };
        var student2 = new Student { User = NewUser("طالب 2"), Grade = grade, ReferralCode = "REF002" };
        db.Students.AddRange(student1, student2);
        await db.SaveChangesAsync();

        var plan = new SubscriptionPlan { Name = "شهري", DurationMonths = 1 };
        db.SubscriptionPlans.Add(plan);
        db.Subscriptions.Add(new Subscription
        {
            Student = student1, Course = publishedCourse, Plan = plan,
            StartDate = DateTime.UtcNow, EndDate = DateTime.UtcNow.AddMonths(1), Status = SubscriptionStatus.Active,
        });
        await db.SaveChangesAsync();

        var handler = new GetPlatformStatsQueryHandler(db);
        var result = await handler.Handle(new GetPlatformStatsQuery(), CancellationToken.None);

        Assert.Equal(2, result.StudentsCount);
        Assert.Equal(1, result.TeachersCount);
        Assert.Equal(1, result.CoursesCount);
        Assert.Equal(1, result.SubscriptionsCount);
    }

    [Fact]
    public async Task Handle_يستبعد_المدرسين_الغير_معتمدين_من_العدد()
    {
        using var db = TestDbContextFactory.Create();
        db.Teachers.Add(new Teacher { User = NewUser("مدرّس معتمد"), IsApproved = true });
        db.Teachers.Add(new Teacher { User = NewUser("مدرّس لسه تحت المراجعة"), IsApproved = false });
        await db.SaveChangesAsync();

        var handler = new GetPlatformStatsQueryHandler(db);
        var result = await handler.Handle(new GetPlatformStatsQuery(), CancellationToken.None);

        Assert.Equal(1, result.TeachersCount);
    }

    [Fact]
    public async Task Handle_يستبعد_المواد_الغير_منشورة_من_العدد()
    {
        using var db = TestDbContextFactory.Create();
        var grade = new Grade { Name = "الصف الأول الثانوي", Level = 1 };
        db.Grades.Add(grade);
        var subject = new Subject { Name = "فيزياء", Grade = grade };
        db.Subjects.Add(subject);
        var teacher = new Teacher { User = NewUser("مدرّس"), IsApproved = true };
        db.Teachers.Add(teacher);

        db.Courses.Add(new Course { Teacher = teacher, Subject = subject, Grade = grade, Title = "منشورة", Price = 100, IsPublished = true });
        db.Courses.Add(new Course { Teacher = teacher, Subject = subject, Grade = grade, Title = "مسودة", Price = 100, IsPublished = false });
        await db.SaveChangesAsync();

        var handler = new GetPlatformStatsQueryHandler(db);
        var result = await handler.Handle(new GetPlatformStatsQuery(), CancellationToken.None);

        Assert.Equal(1, result.CoursesCount);
    }

    [Fact]
    public async Task Handle_يرجع_أصفار_لقاعدة_بيانات_فاضية_من_غير_أي_استثناء()
    {
        using var db = TestDbContextFactory.Create();

        var handler = new GetPlatformStatsQueryHandler(db);
        var result = await handler.Handle(new GetPlatformStatsQuery(), CancellationToken.None);

        Assert.Equal(0, result.StudentsCount);
        Assert.Equal(0, result.TeachersCount);
        Assert.Equal(0, result.CoursesCount);
        Assert.Equal(0, result.SubscriptionsCount);
    }
}
