using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Gamification.Queries.GetLeaderboard;

// لوحة صدارة الطلاب حسب إجمالي نقاط التحفيز - مفلترة بمرحلة الطالب الحالي افتراضيًا (byGrade=true،
// مقارنة طالب ابتدائي بطالب ثانوي مش منطقية) أو لوحة عامة على مستوى المنصة كلها (byGrade=false).
// بترجّع أعلى Top طالب + مركز الطالب الحالي حتى لو مش ضمن الـ Top (عشان يعرف مكانه دايمًا)
public record GetLeaderboardQuery(int CurrentStudentId, bool ByGrade = true, int Top = 50) : IRequest<LeaderboardDto>;

public record LeaderboardEntryDto(
    int Rank, int StudentId, string StudentName, string? ProfileImageUrl,
    int TotalPoints, int BadgeCount, bool IsCurrentUser);

public record LeaderboardDto(List<LeaderboardEntryDto> TopStudents, LeaderboardEntryDto? MyEntry);

public class GetLeaderboardQueryHandler : IRequestHandler<GetLeaderboardQuery, LeaderboardDto>
{
    private readonly IApplicationDbContext _db;

    public GetLeaderboardQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<LeaderboardDto> Handle(GetLeaderboardQuery request, CancellationToken cancellationToken)
    {
        int? gradeId = null;
        if (request.ByGrade)
        {
            gradeId = await _db.Students.Where(s => s.Id == request.CurrentStudentId)
                .Select(s => (int?)s.GradeId).FirstOrDefaultAsync(cancellationToken);
        }

        var studentsQuery = _db.Students.Where(s => s.TotalPoints > 0);
        if (gradeId is not null)
            studentsQuery = studentsQuery.Where(s => s.GradeId == gradeId);

        // الترتيب التنازلي بالنقاط، وعند التعادل الأسبقية للي سجّل نقاطه الأولى قبل (تحفيز على
        // النشاط المبكر بدل ما يفضل الترتيب عشوائي بين المتعادلين)
        var ordered = studentsQuery
            .OrderByDescending(s => s.TotalPoints)
            .ThenBy(s => s.Id)
            .Select(s => new
            {
                s.Id,
                s.User.FullName,
                s.User.ProfileImageUrl,
                s.TotalPoints
            });

        var topRaw = await ordered.Take(request.Top).ToListAsync(cancellationToken);
        var topStudentIds = topRaw.Select(s => s.Id).ToList();

        var badgeCounts = await _db.StudentBadges
            .Where(sb => topStudentIds.Contains(sb.StudentId))
            .GroupBy(sb => sb.StudentId)
            .Select(g => new { StudentId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.StudentId, x => x.Count, cancellationToken);

        var topStudents = topRaw.Select((s, index) => new LeaderboardEntryDto(
            index + 1, s.Id, s.FullName, s.ProfileImageUrl, s.TotalPoints,
            badgeCounts.GetValueOrDefault(s.Id, 0), s.Id == request.CurrentStudentId
        )).ToList();

        LeaderboardEntryDto? myEntry = topStudents.FirstOrDefault(s => s.IsCurrentUser);

        // لو الطالب الحالي مش ضمن الـ Top، بنحسب مركزه الفعلي بشكل منفصل (عدد الطلاب اللي نقاطهم
        // أعلى منه + 1) بدل ما نجيب كل الطلاب ونرتبهم بالكامل - أرخص بكتير لأي عدد طلاب
        if (myEntry is null)
        {
            var me = await _db.Students
                .Where(s => s.Id == request.CurrentStudentId)
                .Select(s => new { s.Id, s.User.FullName, s.User.ProfileImageUrl, s.TotalPoints, s.GradeId })
                .FirstOrDefaultAsync(cancellationToken);

            if (me is not null)
            {
                var higherRankedQuery = _db.Students.Where(s => s.TotalPoints > me.TotalPoints);
                if (gradeId is not null)
                    higherRankedQuery = higherRankedQuery.Where(s => s.GradeId == me.GradeId);

                var higherRankedCount = await higherRankedQuery.CountAsync(cancellationToken);
                var myBadgeCount = await _db.StudentBadges.CountAsync(sb => sb.StudentId == me.Id, cancellationToken);

                myEntry = new LeaderboardEntryDto(
                    higherRankedCount + 1, me.Id, me.FullName, me.ProfileImageUrl, me.TotalPoints, myBadgeCount, true);
            }
        }

        return new LeaderboardDto(topStudents, myEntry);
    }
}
