using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.LiveSessions.Queries.GetLiveSessionAttendance;

// للمدرس: عرض حضور الطلاب لبث معين بعد انتهائه - لازم يكون هو مدرس الجلسة نفسه
public record GetLiveSessionAttendanceQuery(int LiveSessionId, int TeacherId) : IRequest<List<AttendanceItemDto>>;

public record AttendanceItemDto(int StudentId, string StudentName, AttendanceStatus Status, DateTime? JoinedAt, DateTime? LeftAt);

public class GetLiveSessionAttendanceQueryHandler : IRequestHandler<GetLiveSessionAttendanceQuery, List<AttendanceItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetLiveSessionAttendanceQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<AttendanceItemDto>> Handle(GetLiveSessionAttendanceQuery request, CancellationToken cancellationToken)
    {
        var ownsSession = await _db.LiveSessions
            .AnyAsync(s => s.Id == request.LiveSessionId && s.TeacherId == request.TeacherId, cancellationToken);
        if (!ownsSession)
            throw new ForbiddenAccessException();

        var attendanceRecords = await _db.Attendances
            .Include(a => a.Student).ThenInclude(s => s.User)
            .Where(a => a.LiveSessionId == request.LiveSessionId)
            .ToListAsync(cancellationToken);

        var joinLeaveTimes = await _db.LiveSessionAttendances
            .Where(a => a.LiveSessionId == request.LiveSessionId)
            .ToDictionaryAsync(a => a.StudentId, cancellationToken);

        return attendanceRecords.Select(a => new AttendanceItemDto(
            a.StudentId,
            a.Student.User.FullName,
            a.Status,
            joinLeaveTimes.TryGetValue(a.StudentId, out var jl) ? jl.JoinedAt : null,
            joinLeaveTimes.TryGetValue(a.StudentId, out var jl2) ? jl2.LeftAt : null
        )).ToList();
    }
}
