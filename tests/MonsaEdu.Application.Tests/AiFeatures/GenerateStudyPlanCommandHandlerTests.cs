using MonsaEdu.Application.Features.Admin.Queries.GetPlatformSettings;
using MonsaEdu.Application.Features.StudyAssistant.Commands.GenerateStudyPlan;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Application.Tests.Exams;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;
using Xunit;

namespace MonsaEdu.Application.Tests.AiFeatures;

public class GenerateStudyPlanCommandHandlerTests
{
    private const int StudentId = 1;

    private static GenerateStudyPlanCommandHandler CreateHandler(
        MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db,
        FakeStudyAssistantAiClient aiClient,
        FakeSender sender,
        bool adminEnabled = true)
    {
        sender.Responses[typeof(GetPlatformSettingsQuery)] = new PlatformSettingsDto(70m, true, adminEnabled);
        return new GenerateStudyPlanCommandHandler(db, aiClient, sender);
    }

    [Fact]
    public async Task Generate_StudentWithNoGradedItems_StillReturnsAPlanWithZeroSnapshot()
    {
        using var db = TestDbContextFactory.Create();
        var aiClient = new FakeStudyAssistantAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        var result = await handler.Handle(new GenerateStudyPlanCommand(StudentId), CancellationToken.None);

        Assert.True(result.IsAvailable);
        Assert.Equal("نظرة عامة تجريبية.", result.OverviewAr);
        var snapshot = Assert.Single(aiClient.SnapshotsReceived);
        Assert.Equal(0, snapshot.TotalGradedItems);
        Assert.Empty(snapshot.WeakSubjects);
    }

    [Fact]
    public async Task Generate_StudentWithGradedExam_PassesSubjectAverageInSnapshot()
    {
        using var db = TestDbContextFactory.Create();
        var (exam, attempt, mcqQuestion, _) = await ExamTestDataBuilder.SeedExamWithMcqAndEssayAsync(db);

        // نصحّح المحاولة يدويًا (بدل ما نمرّ بكل مسار SubmitExamAttemptCommand) - كل اللي محتاجينه
        // هنا إن فيه عنصر متصحّح واحد على الأقل عشان GenerateStudyPlanCommand يبني Snapshot حقيقي بيه
        attempt.Status = ExamAttemptStatus.Graded;
        attempt.TotalScore = 5m; // درجة السؤال الاختياري بس (5 من 15)
        attempt.SubmittedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var aiClient = new FakeStudyAssistantAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        var result = await handler.Handle(new GenerateStudyPlanCommand(ExamTestDataBuilder.StudentId), CancellationToken.None);

        Assert.True(result.IsAvailable);
        var snapshot = Assert.Single(aiClient.SnapshotsReceived);
        Assert.Equal(1, snapshot.TotalGradedItems);
        Assert.NotNull(snapshot.OverallAveragePercent);
        Assert.Single(snapshot.WeakSubjects);
    }

    [Fact]
    public async Task Generate_WhenAiClientDisabled_ReturnsNotAvailable()
    {
        using var db = TestDbContextFactory.Create();
        var aiClient = new FakeStudyAssistantAiClient { IsEnabled = false };
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        var result = await handler.Handle(new GenerateStudyPlanCommand(StudentId), CancellationToken.None);

        Assert.False(result.IsAvailable);
        Assert.Null(result.OverviewAr);
        Assert.Empty(result.FocusAreasAr);
    }

    [Fact]
    public async Task Generate_WhenAdminDisabledFeature_ReturnsNotAvailableWithoutCallingAiClient()
    {
        using var db = TestDbContextFactory.Create();
        var aiClient = new FakeStudyAssistantAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender, adminEnabled: false);

        var result = await handler.Handle(new GenerateStudyPlanCommand(StudentId), CancellationToken.None);

        Assert.False(result.IsAvailable);
        Assert.Empty(aiClient.SnapshotsReceived);
    }

    // بند تتبّع الاستخدام والتكلفة - كل استدعاء (ناجح أو مش متاح) لازم يتسجّل بمفتاح الميزة الصح
    [Fact]
    public async Task Generate_SuccessfulCall_RecordsUsageLogAsSuccessful()
    {
        using var db = TestDbContextFactory.Create();
        var aiClient = new FakeStudyAssistantAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        await handler.Handle(new GenerateStudyPlanCommand(StudentId), CancellationToken.None);

        var log = Assert.Single(db.AiUsageLogs);
        Assert.Equal(MonsaEdu.Domain.Constants.AiUsageFeatureKeys.StudyPlan, log.FeatureKey);
        Assert.Equal(StudentId, log.UserId);
        Assert.Equal("Student", log.UserRole);
        Assert.True(log.WasSuccessful);
    }
}
