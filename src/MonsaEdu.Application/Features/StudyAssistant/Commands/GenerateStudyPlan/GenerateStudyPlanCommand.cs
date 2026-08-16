using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Extensions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Admin.Queries.GetPlatformSettings;
using MonsaEdu.Application.Features.Analytics.Queries.GetStudentLearningAnalytics;
using MonsaEdu.Application.Features.Attendance.Queries.GetStudentAttendance;
using MonsaEdu.Domain.Constants;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.StudyAssistant.Commands.GenerateStudyPlan;

// تحليل مستوى الطالب واقتراح خطة مذاكرة مخصصة (بند 3.14 في وثيقة المتطلبات) - بيبني على بيانات
// حقيقية موجودة بالفعل (نفس مصدر تحليلات الطالب ومتابعة الحضور)، مش على نص حر بيكتبه الطالب،
// عشان الاقتراح يبقى مبني على أداء فعلي بدل تخمين. مفيش تخزين للنتيجة - بتتحسب وقت الطلب (زرار
// "اقترح لي خطة مذاكرة" في الفرونت إند) عشان الطالب دايمًا يشوف أحدث تحليل بأحدث درجاته
public record GenerateStudyPlanCommand(int StudentId) : IRequest<GenerateStudyPlanResult>;

public record GenerateStudyPlanResult(bool IsAvailable, string? OverviewAr, List<string> FocusAreasAr, List<string> WeeklyActionsAr);

public class GenerateStudyPlanCommandHandler : IRequestHandler<GenerateStudyPlanCommand, GenerateStudyPlanResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IStudyAssistantAiClient _aiClient;
    private readonly ISender _mediator;

    public GenerateStudyPlanCommandHandler(IApplicationDbContext db, IStudyAssistantAiClient aiClient, ISender mediator)
    {
        _db = db;
        _aiClient = aiClient;
        _mediator = mediator;
    }

    public async Task<GenerateStudyPlanResult> Handle(GenerateStudyPlanCommand request, CancellationToken cancellationToken)
    {
        if (!_aiClient.IsEnabled)
        {
            await _db.RecordAiUsageAsync(AiUsageFeatureKeys.StudyPlan, request.StudentId, "Student", wasSuccessful: false, cancellationToken);
            return new GenerateStudyPlanResult(false, null, new List<string>(), new List<string>());
        }

        var platformSettings = await _mediator.Send(new GetPlatformSettingsQuery(), cancellationToken);
        if (!platformSettings.StudyAssistantAiEnabled)
        {
            await _db.RecordAiUsageAsync(AiUsageFeatureKeys.StudyPlan, request.StudentId, "Student", wasSuccessful: false, cancellationToken);
            return new GenerateStudyPlanResult(false, null, new List<string>(), new List<string>());
        }

        var analytics = await AnalyticsQueries.BuildForStudentAsync(_db, request.StudentId, courseId: null, cancellationToken);
        var attendance = await AttendanceQueries.GetForStudentAsync(_db, request.StudentId, cancellationToken);

        double? attendanceRate = null;
        if (attendance.Count > 0)
            attendanceRate = Math.Round(attendance.Count(a => a.Status == AttendanceStatus.Present) * 100.0 / attendance.Count, 1);

        var snapshot = new StudentPerformanceSnapshot(
            analytics.Summary.OverallAveragePercent,
            analytics.Summary.TrendPercent,
            analytics.Summary.TotalGradedItems,
            analytics.WeakSubjects.Select(w => new WeakSubjectSnapshot(w.SubjectName, w.AveragePercent, w.ItemsCount)).ToList(),
            attendanceRate,
            attendance.Count);

        var suggestion = await _aiClient.SuggestStudyPlanAsync(snapshot, cancellationToken);

        await _db.RecordAiUsageAsync(AiUsageFeatureKeys.StudyPlan, request.StudentId, "Student", wasSuccessful: suggestion is not null, cancellationToken);

        return suggestion is null
            ? new GenerateStudyPlanResult(false, null, new List<string>(), new List<string>())
            : new GenerateStudyPlanResult(true, suggestion.OverviewAr, suggestion.FocusAreasAr, suggestion.WeeklyActionsAr);
    }
}
