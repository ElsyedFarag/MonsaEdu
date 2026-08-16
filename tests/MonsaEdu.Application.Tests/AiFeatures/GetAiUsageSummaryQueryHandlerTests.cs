using Microsoft.Extensions.Options;
using MonsaEdu.Application.Common.Options;
using MonsaEdu.Application.Features.Admin.Queries.GetAiUsageSummary;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Constants;
using MonsaEdu.Domain.Entities;
using Xunit;

namespace MonsaEdu.Application.Tests.AiFeatures;

// لوحة تحكم الأدمن لاستخدام وتكلفة ميزات الذكاء الاصطناعي (بند 3.14) - راجع الشرح الكامل
// في GetAiUsageSummaryQuery وAiUsageCostSettings عن حدود دقة التكلفة التقديرية
public class GetAiUsageSummaryQueryHandlerTests
{
    private static GetAiUsageSummaryQueryHandler CreateHandler(
        MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db, AiUsageCostSettings? costSettings = null)
        => new(db, Options.Create(costSettings ?? new AiUsageCostSettings()));

    [Fact]
    public async Task Handle_NoLogsAtAll_ReturnsAllFourFeaturesWithZeroCounts()
    {
        using var db = TestDbContextFactory.Create();
        var handler = CreateHandler(db);

        var result = await handler.Handle(new GetAiUsageSummaryQuery(), CancellationToken.None);

        Assert.Equal(4, result.ByFeature.Count);
        Assert.All(result.ByFeature, f => Assert.Equal(0, f.SuccessfulCalls));
        Assert.Equal(0, result.TotalSuccessfulCalls);
        Assert.Equal(0m, result.TotalEstimatedCostUsd);
    }

    [Fact]
    public async Task Handle_MixedLogs_AggregatesCorrectlyPerFeatureAndComputesEstimatedCost()
    {
        using var db = TestDbContextFactory.Create();
        db.AiUsageLogs.AddRange(
            new AiUsageLog { FeatureKey = AiUsageFeatureKeys.GenerateExamQuestions, UserId = 1, UserRole = "Teacher", WasSuccessful = true },
            new AiUsageLog { FeatureKey = AiUsageFeatureKeys.GenerateExamQuestions, UserId = 1, UserRole = "Teacher", WasSuccessful = true },
            new AiUsageLog { FeatureKey = AiUsageFeatureKeys.GenerateExamQuestions, UserId = 2, UserRole = "Teacher", WasSuccessful = false },
            new AiUsageLog { FeatureKey = AiUsageFeatureKeys.StudyAssistantChat, UserId = 3, UserRole = "Student", WasSuccessful = true });
        await db.SaveChangesAsync();

        var costSettings = new AiUsageCostSettings { GenerateExamQuestionsCostUsd = 0.10m, StudyAssistantChatCostUsd = 0.01m };
        var handler = CreateHandler(db, costSettings);

        var result = await handler.Handle(new GetAiUsageSummaryQuery(), CancellationToken.None);

        var examFeature = result.ByFeature.Single(f => f.FeatureKey == AiUsageFeatureKeys.GenerateExamQuestions);
        Assert.Equal(2, examFeature.SuccessfulCalls);
        Assert.Equal(1, examFeature.FailedOrUnavailableCalls);
        Assert.Equal(0.20m, examFeature.EstimatedCostUsd); // 2 * 0.10

        var chatFeature = result.ByFeature.Single(f => f.FeatureKey == AiUsageFeatureKeys.StudyAssistantChat);
        Assert.Equal(1, chatFeature.SuccessfulCalls);
        Assert.Equal(0.01m, chatFeature.EstimatedCostUsd);

        Assert.Equal(3, result.TotalSuccessfulCalls);
        Assert.Equal(1, result.TotalFailedOrUnavailableCalls);
        Assert.Equal(0.21m, result.TotalEstimatedCostUsd);
    }

    [Fact]
    public async Task Handle_LogsOutsideDateRange_AreExcluded()
    {
        using var db = TestDbContextFactory.Create();
        db.AiUsageLogs.Add(new AiUsageLog
        {
            FeatureKey = AiUsageFeatureKeys.StudyPlan,
            UserId = 1,
            UserRole = "Student",
            WasSuccessful = true,
            CreatedAt = DateTime.UtcNow.AddDays(-60), // أقدم من نطاق آخر 30 يوم الافتراضي
        });
        await db.SaveChangesAsync();

        var handler = CreateHandler(db);
        var result = await handler.Handle(new GetAiUsageSummaryQuery(), CancellationToken.None);

        Assert.Equal(0, result.TotalSuccessfulCalls);
    }

    [Fact]
    public async Task Handle_ExplicitDateRange_IncludesLogInRange()
    {
        using var db = TestDbContextFactory.Create();
        var oldDate = DateTime.UtcNow.AddDays(-60);
        db.AiUsageLogs.Add(new AiUsageLog
        {
            FeatureKey = AiUsageFeatureKeys.StudyPlan, UserId = 1, UserRole = "Student", WasSuccessful = true, CreatedAt = oldDate,
        });
        await db.SaveChangesAsync();

        var handler = CreateHandler(db);
        var result = await handler.Handle(
            new GetAiUsageSummaryQuery(FromDate: oldDate.AddDays(-1), ToDate: oldDate.AddDays(1)), CancellationToken.None);

        Assert.Equal(1, result.TotalSuccessfulCalls);
    }
}
