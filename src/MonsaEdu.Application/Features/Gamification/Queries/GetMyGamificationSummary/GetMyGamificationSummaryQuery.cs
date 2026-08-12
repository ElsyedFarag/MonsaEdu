using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Gamification.Queries.GetMyGamificationSummary;

// ملخص التحفيز الكامل للطالب الحالي: إجمالي النقاط، ترتيبه بين زملائه في نفس المرحلة، وقائمة
// الشارات (اللي حصل عليها + اللي لسه مقفولة مع نسبة التقدم فيها) - المصدر الأساسي لواجهة
// "نقاطي وشاراتي" في لوحة تحكم الطالب
public record GetMyGamificationSummaryQuery(int StudentId) : IRequest<MyGamificationSummaryDto>;

public record EarnedBadgeDto(int BadgeId, string Code, string NameAr, string DescriptionAr, string IconEmoji, DateTime EarnedAt);

public record LockedBadgeDto(int BadgeId, string Code, string NameAr, string DescriptionAr, string IconEmoji, int CurrentValue, int Threshold);

public record MyGamificationSummaryDto(
    int TotalPoints, int RankInGrade, int GradeId, string GradeName,
    List<EarnedBadgeDto> EarnedBadges, List<LockedBadgeDto> LockedBadges);

public class GetMyGamificationSummaryQueryHandler : IRequestHandler<GetMyGamificationSummaryQuery, MyGamificationSummaryDto>
{
    private readonly IApplicationDbContext _db;

    public GetMyGamificationSummaryQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<MyGamificationSummaryDto> Handle(GetMyGamificationSummaryQuery request, CancellationToken cancellationToken)
    {
        var student = await _db.Students.Include(s => s.Grade)
            .FirstOrDefaultAsync(s => s.Id == request.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), request.StudentId);

        var rankInGrade = await _db.Students
            .CountAsync(s => s.GradeId == student.GradeId && s.TotalPoints > student.TotalPoints, cancellationToken) + 1;

        var earnedBadges = await _db.StudentBadges
            .Where(sb => sb.StudentId == request.StudentId)
            .OrderByDescending(sb => sb.EarnedAt)
            .Select(sb => new EarnedBadgeDto(sb.BadgeId, sb.Badge.Code, sb.Badge.NameAr, sb.Badge.DescriptionAr, sb.Badge.IconEmoji, sb.EarnedAt))
            .ToListAsync(cancellationToken);

        var earnedBadgeIds = earnedBadges.Select(b => b.BadgeId).ToHashSet();

        var lockedBadgesRaw = await _db.Badges
            .Where(b => b.IsActive && !earnedBadgeIds.Contains(b.Id))
            .OrderBy(b => b.DisplayOrder)
            .ToListAsync(cancellationToken);

        // نفس منطق حساب معيار الاستحقاق في GamificationService.GetCriteriaValueAsync بالظبط -
        // عدد PointTransactions بسبب معيّن = عدد مرات تحقق الحدث ده (راجع تعليق الدالة هناك للتفصيل)
        var pointCountsByReason = await _db.PointTransactions
            .Where(p => p.StudentId == request.StudentId)
            .GroupBy(p => p.Reason)
            .Select(g => new { Reason = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Reason, x => x.Count, cancellationToken);

        int GetCurrentValue(BadgeCriteriaType criteriaType) => criteriaType switch
        {
            BadgeCriteriaType.PointsThreshold => student.TotalPoints,
            BadgeCriteriaType.LessonsCompletedCount => pointCountsByReason.GetValueOrDefault(PointReason.LessonCompleted),
            BadgeCriteriaType.ExamsPassedCount => pointCountsByReason.GetValueOrDefault(PointReason.ExamPassed),
            BadgeCriteriaType.PerfectExamScoreCount => pointCountsByReason.GetValueOrDefault(PointReason.PerfectExamScore),
            BadgeCriteriaType.AttendancePresentCount => pointCountsByReason.GetValueOrDefault(PointReason.AttendancePresent),
            BadgeCriteriaType.CoursesCompletedCount => pointCountsByReason.GetValueOrDefault(PointReason.CourseCompleted),
            BadgeCriteriaType.AssignmentsOnTimeCount => pointCountsByReason.GetValueOrDefault(PointReason.AssignmentSubmittedOnTime),
            _ => 0
        };

        var lockedBadges = lockedBadgesRaw
            .Select(b => new LockedBadgeDto(b.Id, b.Code, b.NameAr, b.DescriptionAr, b.IconEmoji, GetCurrentValue(b.CriteriaType), b.Threshold))
            .ToList();

        return new MyGamificationSummaryDto(
            student.TotalPoints, rankInGrade, student.GradeId, student.Grade.Name, earnedBadges, lockedBadges);
    }
}
