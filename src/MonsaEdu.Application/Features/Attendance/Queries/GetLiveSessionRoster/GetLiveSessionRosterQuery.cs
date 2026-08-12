using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Attendance.Queries.GetLiveSessionRoster;

// قائمة الطلاب المشتركين في مادة البث المباشر، مع حالة حضورهم المسجّلة يدويًا (لو موجودة)
// ووقت دخولهم الفعلي للبث (لو دخلوا فعلًا) - بيستخدمها المدرس كنقطة بداية لتسجيل الحضور بدل ما يبدأ من الصفر
public record GetLiveSessionRosterQuery(int LiveSessionId, int TeacherId) : IRequest<List<RosterEntryDto>>;

public record RosterEntryDto(int StudentId, string StudentName, AttendanceStatus? Status, DateTime? JoinedAt);

public class GetLiveSessionRosterQueryHandler : IRequestHandler<GetLiveSessionRosterQuery, List<RosterEntryDto>>
{
    private readonly IApplicationDbContext _db;

    public GetLiveSessionRosterQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<RosterEntryDto>> Handle(GetLiveSessionRosterQuery request, CancellationToken cancellationToken)
    {
        var session = await _db.LiveSessions.FirstOrDefaultAsync(ls => ls.Id == request.LiveSessionId, cancellationToken)
            ?? throw new NotFoundException(nameof(global::MonsaEdu.Domain.Entities.LiveSession), request.LiveSessionId);

        if (session.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        var subscribedStudents = await _db.Subscriptions
            .Where(s => s.CourseId == session.CourseId && s.Status == SubscriptionStatus.Active)
            .Select(s => new { s.StudentId, s.Student.User.FullName })
            .Distinct()
            .ToListAsync(cancellationToken);

        var attendanceRecords = await _db.Attendances
            .Where(a => a.LiveSessionId == request.LiveSessionId)
            .ToListAsync(cancellationToken);

        var joinTimes = await _db.LiveSessionAttendances
            .Where(la => la.LiveSessionId == request.LiveSessionId)
            .ToListAsync(cancellationToken);

        return subscribedStudents
            .Select(s => new RosterEntryDto(
                s.StudentId,
                s.FullName,
                attendanceRecords.FirstOrDefault(a => a.StudentId == s.StudentId)?.Status,
                joinTimes.FirstOrDefault(j => j.StudentId == s.StudentId)?.JoinedAt))
            .ToList();
    }
}
