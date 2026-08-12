using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Attendance.Queries.GetStudentAttendance;

public record AttendanceRecordDto(int Id, string CourseTitle, string? SessionTitle, DateTime RecordedAt, AttendanceStatus Status);

// سجل حضور الطالب لنفسه
public record GetStudentAttendanceQuery(int StudentId) : IRequest<List<AttendanceRecordDto>>;

public class GetStudentAttendanceQueryHandler : IRequestHandler<GetStudentAttendanceQuery, List<AttendanceRecordDto>>
{
    private readonly IApplicationDbContext _db;

    public GetStudentAttendanceQueryHandler(IApplicationDbContext db) => _db = db;

    public Task<List<AttendanceRecordDto>> Handle(GetStudentAttendanceQuery request, CancellationToken cancellationToken)
        => AttendanceQueries.GetForStudentAsync(_db, request.StudentId, cancellationToken);
}

// سجل حضور طالب مرتبط بولي أمر - بيتأكد إن رابط الأبوة موافَق عليه من الإدارة قبل ما يرجّع أي بيانات
public record GetChildAttendanceQuery(int ParentId, int StudentId) : IRequest<List<AttendanceRecordDto>>;

public class GetChildAttendanceQueryHandler : IRequestHandler<GetChildAttendanceQuery, List<AttendanceRecordDto>>
{
    private readonly IApplicationDbContext _db;

    public GetChildAttendanceQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<AttendanceRecordDto>> Handle(GetChildAttendanceQuery request, CancellationToken cancellationToken)
    {
        var linkApproved = await _db.ParentStudentLinks.AnyAsync(l =>
            l.ParentId == request.ParentId && l.StudentId == request.StudentId && l.Status == LinkStatus.Approved, cancellationToken);
        if (!linkApproved)
            throw new ForbiddenAccessException();

        return await AttendanceQueries.GetForStudentAsync(_db, request.StudentId, cancellationToken);
    }
}

internal static class AttendanceQueries
{
    public static async Task<List<AttendanceRecordDto>> GetForStudentAsync(IApplicationDbContext db, int studentId, CancellationToken cancellationToken)
    {
        return await db.Attendances
            .Where(a => a.StudentId == studentId)
            .Include(a => a.LiveSession).ThenInclude(ls => ls!.Course)
            .OrderByDescending(a => a.RecordedAt)
            .Select(a => new AttendanceRecordDto(
                a.Id,
                a.LiveSession != null ? a.LiveSession.Course.Title : "-",
                a.LiveSession != null ? a.LiveSession.Title : null,
                a.RecordedAt,
                a.Status))
            .ToListAsync(cancellationToken);
    }
}
