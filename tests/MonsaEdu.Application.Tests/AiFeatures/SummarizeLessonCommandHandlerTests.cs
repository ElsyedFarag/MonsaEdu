using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Features.Admin.Queries.GetPlatformSettings;
using MonsaEdu.Application.Features.Lessons.Commands.SummarizeLesson;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;
using Xunit;

namespace MonsaEdu.Application.Tests.AiFeatures;

public class SummarizeLessonCommandHandlerTests
{
    private const int TeacherId = 20;
    private const int StudentId = 1;
    private const int CourseId = 10;

    private static async Task<Lesson> SeedLessonAsync(
        MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db, bool isFreePreview = false)
    {
        var course = new Course { Id = CourseId, TeacherId = TeacherId, SubjectId = 30, GradeId = 1, Title = "مادة تجريبية", Price = 50 };
        db.Courses.Add(course);

        var lesson = new Lesson { CourseId = CourseId, Title = "درس تجريبي", OrderIndex = 0, IsFreePreview = isFreePreview };
        db.Lessons.Add(lesson);
        await db.SaveChangesAsync();
        return lesson;
    }

    private static SummarizeLessonCommandHandler CreateHandler(
        MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db, FakeEducationalContentAiClient aiClient, FakeSender sender)
    {
        sender.Responses[typeof(GetPlatformSettingsQuery)] = new PlatformSettingsDto(70m, true, true);
        return new SummarizeLessonCommandHandler(db, aiClient, new FakeRemoteFileDownloader(), sender);
    }

    [Fact]
    public async Task Summarize_FreePreviewLesson_IsAccessibleToAnyStudent()
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db, isFreePreview: true);
        var aiClient = new FakeEducationalContentAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        var result = await handler.Handle(new SummarizeLessonCommand(lesson.Id, StudentId, null, false), CancellationToken.None);

        Assert.True(result.IsAvailable);
        Assert.Equal("ملخص تجريبي.", result.SummaryAr);
    }

    [Fact]
    public async Task Summarize_PaidLessonWithoutSubscription_ThrowsForbidden()
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db, isFreePreview: false);
        var aiClient = new FakeEducationalContentAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        await Assert.ThrowsAsync<ForbiddenAccessException>(
            () => handler.Handle(new SummarizeLessonCommand(lesson.Id, StudentId, null, false), CancellationToken.None));
    }

    [Fact]
    public async Task Summarize_PaidLessonWithActiveSubscription_Succeeds()
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db, isFreePreview: false);
        db.Subscriptions.Add(new Subscription
        {
            StudentId = StudentId,
            CourseId = CourseId,
            PlanId = 1,
            StartDate = DateTime.UtcNow.AddDays(-1),
            EndDate = DateTime.UtcNow.AddDays(30),
            Status = SubscriptionStatus.Active,
        });
        await db.SaveChangesAsync();

        var aiClient = new FakeEducationalContentAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        var result = await handler.Handle(new SummarizeLessonCommand(lesson.Id, StudentId, null, false), CancellationToken.None);

        Assert.True(result.IsAvailable);
    }

    [Fact]
    public async Task Summarize_ByOwningTeacher_SucceedsWithoutSubscription()
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db, isFreePreview: false);
        var aiClient = new FakeEducationalContentAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        var result = await handler.Handle(new SummarizeLessonCommand(lesson.Id, null, TeacherId, false), CancellationToken.None);

        Assert.True(result.IsAvailable);
    }

    [Fact]
    public async Task Summarize_ByPrivilegedStaff_SucceedsWithoutSubscription()
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db, isFreePreview: false);
        var aiClient = new FakeEducationalContentAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        var result = await handler.Handle(new SummarizeLessonCommand(lesson.Id, null, null, true), CancellationToken.None);

        Assert.True(result.IsAvailable);
    }

    // بند تتبّع الاستخدام والتكلفة - لوجود صلاحية بس (Staff)، بنسجّل بدون معرّف مستخدم مرتبط
    [Fact]
    public async Task Summarize_ByPrivilegedStaff_RecordsUsageLogWithoutUserId()
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db, isFreePreview: true);
        var aiClient = new FakeEducationalContentAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        await handler.Handle(new SummarizeLessonCommand(lesson.Id, null, null, true), CancellationToken.None);

        var log = Assert.Single(db.AiUsageLogs);
        Assert.Equal(MonsaEdu.Domain.Constants.AiUsageFeatureKeys.SummarizeLesson, log.FeatureKey);
        Assert.Null(log.UserId);
        Assert.Equal("Staff", log.UserRole);
        Assert.True(log.WasSuccessful);
    }

    [Fact]
    public async Task Summarize_ByStudent_RecordsUsageLogWithStudentId()
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db, isFreePreview: true);
        var aiClient = new FakeEducationalContentAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        await handler.Handle(new SummarizeLessonCommand(lesson.Id, StudentId, null, false), CancellationToken.None);

        var log = Assert.Single(db.AiUsageLogs);
        Assert.Equal(StudentId, log.UserId);
        Assert.Equal("Student", log.UserRole);
    }
}
