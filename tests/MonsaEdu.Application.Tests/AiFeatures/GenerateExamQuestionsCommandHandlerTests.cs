using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Features.Admin.Queries.GetPlatformSettings;
using MonsaEdu.Application.Features.Exams.Commands.GenerateExamQuestions;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;
using Xunit;

namespace MonsaEdu.Application.Tests.AiFeatures;

public class GenerateExamQuestionsCommandHandlerTests
{
    private const int TeacherId = 20;
    private const int CourseId = 10;
    private const int SubjectId = 30;

    private static async Task<Lesson> SeedLessonAsync(
        MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db, int teacherId = TeacherId)
    {
        var subject = new Subject { Id = SubjectId, Name = "مادة تجريبية", GradeId = 1 };
        db.Subjects.Add(subject);

        var course = new Course { Id = CourseId, TeacherId = teacherId, SubjectId = SubjectId, GradeId = 1, Title = "مادة تجريبية", Price = 0 };
        db.Courses.Add(course);
        await db.SaveChangesAsync();

        var lesson = new Lesson { CourseId = CourseId, Title = "درس تجريبي", OrderIndex = 0 };
        db.Lessons.Add(lesson);
        await db.SaveChangesAsync();
        return lesson;
    }

    private static GenerateExamQuestionsCommandHandler CreateHandler(
        MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db,
        FakeEducationalContentAiClient aiClient,
        FakeSender sender,
        bool adminEnabled = true)
    {
        sender.Responses[typeof(GetPlatformSettingsQuery)] = new PlatformSettingsDto(70m, adminEnabled, true);
        return new GenerateExamQuestionsCommandHandler(db, aiClient, new FakeRemoteFileDownloader(), sender);
    }

    [Fact]
    public async Task Generate_ByOwningTeacher_ReturnsSuggestedQuestions()
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db);
        var aiClient = new FakeEducationalContentAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        var command = new GenerateExamQuestionsCommand(lesson.Id, TeacherId, 5, QuestionType.MCQ, DifficultyLevel.Medium, null);
        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsAvailable);
        Assert.Equal(SubjectId, result.SubjectId);
        Assert.Single(result.Questions);
        Assert.Equal("سؤال تجريبي؟", result.Questions[0].QuestionText);
    }

    [Fact]
    public async Task Generate_ByTeacherWhoDoesNotOwnCourse_ThrowsForbidden()
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db, teacherId: TeacherId);
        var aiClient = new FakeEducationalContentAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        var command = new GenerateExamQuestionsCommand(lesson.Id, TeacherId + 999, 5, QuestionType.MCQ, DifficultyLevel.Medium, null);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Generate_UnknownLesson_ThrowsNotFound()
    {
        using var db = TestDbContextFactory.Create();
        var aiClient = new FakeEducationalContentAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        var command = new GenerateExamQuestionsCommand(999_999, TeacherId, 5, QuestionType.MCQ, DifficultyLevel.Medium, null);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Generate_WhenAiClientDisabled_ReturnsNotAvailableWithoutThrowing()
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db);
        var aiClient = new FakeEducationalContentAiClient { IsEnabled = false };
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        var command = new GenerateExamQuestionsCommand(lesson.Id, TeacherId, 5, QuestionType.MCQ, DifficultyLevel.Medium, null);
        var result = await handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsAvailable);
        Assert.Empty(result.Questions);
    }

    // حتى لو مفتاح الـ API شغّال (appsettings.json)، الأدمن ممكن يكون قفل الميزة من لوحة التحكم -
    // الاتنين لازم يكونوا مفعّلين مع بعض (راجع PlatformSettingKeys.EducationalContentAiEnabled)
    [Fact]
    public async Task Generate_WhenAdminDisabledFeatureInSettings_ReturnsNotAvailableEvenIfAiClientEnabled()
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db);
        var aiClient = new FakeEducationalContentAiClient { IsEnabled = true };
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender, adminEnabled: false);

        var command = new GenerateExamQuestionsCommand(lesson.Id, TeacherId, 5, QuestionType.MCQ, DifficultyLevel.Medium, null);
        var result = await handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsAvailable);
        Assert.Empty(aiClient.QuestionRequestsReceived);
    }

    // بند تتبّع الاستخدام والتكلفة - كل استدعاء (ناجح أو مش متاح) لازم يتسجّل بمفتاح الميزة الصح
    [Fact]
    public async Task Generate_SuccessfulCall_RecordsUsageLogAsSuccessful()
    {
        using var db = TestDbContextFactory.Create();
        var lesson = await SeedLessonAsync(db);
        var aiClient = new FakeEducationalContentAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        await handler.Handle(
            new GenerateExamQuestionsCommand(lesson.Id, TeacherId, 5, QuestionType.MCQ, DifficultyLevel.Medium, null),
            CancellationToken.None);

        var log = Assert.Single(db.AiUsageLogs);
        Assert.Equal(MonsaEdu.Domain.Constants.AiUsageFeatureKeys.GenerateExamQuestions, log.FeatureKey);
        Assert.Equal(TeacherId, log.UserId);
        Assert.Equal("Teacher", log.UserRole);
        Assert.True(log.WasSuccessful);
    }
}
