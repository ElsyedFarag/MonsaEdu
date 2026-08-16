using MonsaEdu.Application.Features.Admin.Queries.GetPlatformSettings;
using MonsaEdu.Application.Features.StudyAssistant.Commands.AskStudyAssistant;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Constants;
using Xunit;

namespace MonsaEdu.Application.Tests.AiFeatures;

public class AskStudyAssistantCommandHandlerTests
{
    private const int StudentId = 1;

    private static AskStudyAssistantCommandHandler CreateHandler(
        MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db,
        FakeStudyAssistantAiClient aiClient, FakeSender sender, bool adminEnabled = true)
    {
        sender.Responses[typeof(GetPlatformSettingsQuery)] = new PlatformSettingsDto(70m, true, adminEnabled);
        return new AskStudyAssistantCommandHandler(db, aiClient, sender);
    }

    [Fact]
    public async Task Ask_WhenEnabled_ReturnsReplyFromAiClient()
    {
        using var db = TestDbContextFactory.Create();
        var aiClient = new FakeStudyAssistantAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        var command = new AskStudyAssistantCommand(StudentId, new List<ChatTurnInput>(), "ازاي أذاكر الرياضيات كويس؟", null);
        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.IsAvailable);
        Assert.Equal("رد تجريبي من المساعد الدراسي.", result.Reply);
    }

    [Fact]
    public async Task Ask_PassesFullHistoryAndMessageToAiClient()
    {
        using var db = TestDbContextFactory.Create();
        var aiClient = new FakeStudyAssistantAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        var history = new List<ChatTurnInput> { new("user", "سؤال أول"), new("assistant", "رد أول") };
        var command = new AskStudyAssistantCommand(StudentId, history, "سؤال تاني", "مادة العلوم");
        await handler.Handle(command, CancellationToken.None);

        var sentRequest = Assert.Single(aiClient.ChatRequestsReceived);
        Assert.Equal(2, sentRequest.History.Count);
        Assert.Equal("سؤال تاني", sentRequest.Message);
        Assert.Equal("مادة العلوم", sentRequest.CourseContext);
    }

    [Fact]
    public async Task Ask_WhenAiClientDisabled_ReturnsNotAvailable()
    {
        using var db = TestDbContextFactory.Create();
        var aiClient = new FakeStudyAssistantAiClient { IsEnabled = false };
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        var command = new AskStudyAssistantCommand(StudentId, new List<ChatTurnInput>(), "سؤال", null);
        var result = await handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsAvailable);
        Assert.Null(result.Reply);
    }

    [Fact]
    public async Task Ask_WhenAdminDisabledFeature_ReturnsNotAvailableWithoutCallingAiClient()
    {
        using var db = TestDbContextFactory.Create();
        var aiClient = new FakeStudyAssistantAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender, adminEnabled: false);

        var command = new AskStudyAssistantCommand(StudentId, new List<ChatTurnInput>(), "سؤال", null);
        var result = await handler.Handle(command, CancellationToken.None);

        Assert.False(result.IsAvailable);
        Assert.Empty(aiClient.ChatRequestsReceived);
    }

    // بند تتبّع الاستخدام والتكلفة - كل استدعاء (ناجح أو مش متاح) لازم يتسجّل بمفتاح الميزة الصح
    [Fact]
    public async Task Ask_SuccessfulCall_RecordsUsageLogAsSuccessful()
    {
        using var db = TestDbContextFactory.Create();
        var aiClient = new FakeStudyAssistantAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender);

        await handler.Handle(new AskStudyAssistantCommand(StudentId, new List<ChatTurnInput>(), "سؤال", null), CancellationToken.None);

        var log = Assert.Single(db.AiUsageLogs);
        Assert.Equal(AiUsageFeatureKeys.StudyAssistantChat, log.FeatureKey);
        Assert.Equal(StudentId, log.UserId);
        Assert.Equal("Student", log.UserRole);
        Assert.True(log.WasSuccessful);
    }

    [Fact]
    public async Task Ask_WhenAdminDisabledFeature_StillRecordsUsageLogAsUnsuccessful()
    {
        using var db = TestDbContextFactory.Create();
        var aiClient = new FakeStudyAssistantAiClient();
        var sender = new FakeSender();
        var handler = CreateHandler(db, aiClient, sender, adminEnabled: false);

        await handler.Handle(new AskStudyAssistantCommand(StudentId, new List<ChatTurnInput>(), "سؤال", null), CancellationToken.None);

        var log = Assert.Single(db.AiUsageLogs);
        Assert.False(log.WasSuccessful);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validator_EmptyMessage_FailsValidation(string message)
    {
        var validator = new AskStudyAssistantCommandValidator();
        var result = validator.Validate(new AskStudyAssistantCommand(StudentId, new List<ChatTurnInput>(), message, null));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validator_TooLongHistory_FailsValidation()
    {
        var validator = new AskStudyAssistantCommandValidator();
        var longHistory = Enumerable.Range(0, 41).Select(i => new ChatTurnInput("user", $"رسالة {i}")).ToList();
        var result = validator.Validate(new AskStudyAssistantCommand(StudentId, longHistory, "سؤال", null));

        Assert.False(result.IsValid);
    }
}
