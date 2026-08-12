using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Common.Services;

// التنفيذ الفعلي لمنح نقاط التحفيز وترقية الشارات تلقائيًا. عمدًا مكانها هنا (Application)
// مش Infrastructure لأنها بتعتمد على IApplicationDbContext بس، زي ReferralCodeGenerator بالظبط -
// مفيش داعي لطبقة Infrastructure إضافية لخدمة منطقها كله CRUD عادي.
public class GamificationService : IGamificationService
{
    private readonly IApplicationDbContext _db;

    public GamificationService(IApplicationDbContext db) => _db = db;

    public async Task AwardPointsAsync(
        int studentId,
        int points,
        PointReason reason,
        string? referenceType = null,
        int? referenceId = null,
        CancellationToken cancellationToken = default)
    {
        if (points <= 0) return;

        // منع منح نفس النقاط مرتين لنفس الحدث بالظبط (مثلًا نفس الدرس أو نفس محاولة الامتحان) -
        // بيحمي من التكرار لو الـ Handler المستدعي اتنادى أكتر من مرة لأي سبب (إعادة محاولة، Race..)
        if (referenceType is not null && referenceId is not null)
        {
            var alreadyAwarded = await _db.PointTransactions.AnyAsync(p =>
                p.StudentId == studentId && p.Reason == reason &&
                p.ReferenceType == referenceType && p.ReferenceId == referenceId, cancellationToken);
            if (alreadyAwarded) return;
        }

        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == studentId, cancellationToken);
        if (student is null) return; // مفيش داعي نرمي استثناء - منح النقاط عملية ثانوية مش أساسية للـ Handler المستدعي

        _db.PointTransactions.Add(new PointTransaction
        {
            StudentId = studentId,
            Points = points,
            Reason = reason,
            ReferenceType = referenceType,
            ReferenceId = referenceId
        });
        student.TotalPoints += points;

        await _db.SaveChangesAsync(cancellationToken);

        await CheckAndAwardBadgesAsync(student, cancellationToken);
    }

    // بعد أي منح نقاط، بنفحص كل الشارات النشطة اللي الطالب لسه ماحصلش عليها، ولو حقق معيارها
    // (نقاط كافية أو عدد مرات حدث معيّن) بنمنحها له فورًا + نبعتله إشعار داخلي بالمناسبة
    private async Task CheckAndAwardBadgesAsync(Student student, CancellationToken cancellationToken)
    {
        var earnedBadgeIds = await _db.StudentBadges
            .Where(sb => sb.StudentId == student.Id)
            .Select(sb => sb.BadgeId)
            .ToListAsync(cancellationToken);

        var candidateBadges = await _db.Badges
            .Where(b => b.IsActive && !earnedBadgeIds.Contains(b.Id))
            .ToListAsync(cancellationToken);

        if (candidateBadges.Count == 0) return;

        var newlyEarned = new List<Badge>();

        foreach (var badge in candidateBadges)
        {
            var currentValue = await GetCriteriaValueAsync(student, badge.CriteriaType, cancellationToken);
            if (currentValue >= badge.Threshold)
            {
                _db.StudentBadges.Add(new StudentBadge { StudentId = student.Id, BadgeId = badge.Id });
                newlyEarned.Add(badge);
            }
        }

        if (newlyEarned.Count == 0) return;
        await _db.SaveChangesAsync(cancellationToken);

        // إشعار داخلي بسيط بس (InApp) - مش محتاجين نزعج الطالب ببريد/SMS لكل شارة، الإشعار
        // جوه المنصة (جرس الإشعارات) كافي لحظة الإنجاز واللوحة بتعرض الشارات الجديدة كمان
        foreach (var badge in newlyEarned)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = student.UserId,
                Title = "شارة إنجاز جديدة! 🎉",
                Body = $"مبروك، حصلت على شارة \"{badge.NameAr}\" ({badge.IconEmoji})",
                Channel = NotificationChannel.InApp,
                IsRead = false
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    // بفضل قاعدة "نقطة واحدة لكل حدث" في AwardPointsAsync (فحص التكرار بالأعلى)، عدد
    // PointTransactions بسبب (Reason) معيّن للطالب = عدد مرات تحقق الحدث ده بالظبط - مفيش داعي
    // نستعلم على جداول Lessons/Attendances/إلخ من جديد، PointTransaction هي مصدر الحقيقة الوحيد
    private async Task<int> GetCriteriaValueAsync(Student student, BadgeCriteriaType criteriaType, CancellationToken cancellationToken)
    {
        if (criteriaType == BadgeCriteriaType.PointsThreshold)
            return student.TotalPoints;

        var reason = criteriaType switch
        {
            BadgeCriteriaType.LessonsCompletedCount => PointReason.LessonCompleted,
            BadgeCriteriaType.ExamsPassedCount => PointReason.ExamPassed,
            BadgeCriteriaType.PerfectExamScoreCount => PointReason.PerfectExamScore,
            BadgeCriteriaType.AttendancePresentCount => PointReason.AttendancePresent,
            BadgeCriteriaType.CoursesCompletedCount => PointReason.CourseCompleted,
            BadgeCriteriaType.AssignmentsOnTimeCount => PointReason.AssignmentSubmittedOnTime,
            _ => (PointReason?)null
        };

        if (reason is null) return 0;

        return await _db.PointTransactions
            .CountAsync(p => p.StudentId == student.Id && p.Reason == reason.Value, cancellationToken);
    }
}
