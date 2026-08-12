using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Attendance.Commands.MarkAttendance;

// تسجيل حضور/غياب/تأخير الطلاب لبث مباشر معيّن - المدرس المالك للمادة بس يقدر يسجّله.
// لو الطالب كان له سجل حضور قبل كده لنفس البث، بيتحدّث بدل ما يتكرر
//
// ملحوظة: بنستخدم المسار الكامل global::MonsaEdu.Domain.Entities.Attendance/LiveSession صراحةً هنا
// (مش using عادي) لأن الـ namespace الحالي فيه جزء اسمه "Attendance" بالظبط زي اسم الكيان،
// وده ممكن يلخبط المُصرّف (C# ambiguity بين اسم Namespace واسم Type)
public record MarkAttendanceCommand(int LiveSessionId, int TeacherId, List<AttendanceEntry> Entries) : IRequest<Unit>;

public record AttendanceEntry(int StudentId, AttendanceStatus Status);

public class MarkAttendanceCommandValidator : AbstractValidator<MarkAttendanceCommand>
{
    public MarkAttendanceCommandValidator()
    {
        RuleFor(x => x.Entries).NotEmpty();
    }
}

public class MarkAttendanceCommandHandler : IRequestHandler<MarkAttendanceCommand, Unit>
{
    // نفس قيمة AttendancePoints في EndLiveSessionCommandHandler بالظبط - نفس مرجع النقاط
    // (LiveSession + StudentId) بيمنع منح نقاط مضاعفة لو الحضور اتسجّل تلقائيًا قبل كده ثم عدّله المدرس
    private const int AttendancePoints = 5;

    private readonly IApplicationDbContext _db;
    private readonly IGamificationService _gamification;

    public MarkAttendanceCommandHandler(IApplicationDbContext db, IGamificationService gamification)
    {
        _db = db;
        _gamification = gamification;
    }

    public async Task<Unit> Handle(MarkAttendanceCommand request, CancellationToken cancellationToken)
    {
        var session = await _db.LiveSessions.FirstOrDefaultAsync(ls => ls.Id == request.LiveSessionId, cancellationToken)
            ?? throw new NotFoundException(nameof(global::MonsaEdu.Domain.Entities.LiveSession), request.LiveSessionId);

        if (session.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        var existingRecords = await _db.Attendances
            .Where(a => a.LiveSessionId == request.LiveSessionId)
            .ToListAsync(cancellationToken);

        foreach (var entry in request.Entries)
        {
            var record = existingRecords.FirstOrDefault(a => a.StudentId == entry.StudentId);
            if (record is not null)
            {
                record.Status = entry.Status;
                record.RecordedAt = DateTime.UtcNow;
            }
            else
            {
                _db.Attendances.Add(new global::MonsaEdu.Domain.Entities.Attendance
                {
                    StudentId = entry.StudentId,
                    LiveSessionId = request.LiveSessionId,
                    Status = entry.Status,
                    RecordedAt = DateTime.UtcNow
                });
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        foreach (var entry in request.Entries.Where(e => e.Status == AttendanceStatus.Present))
        {
            await _gamification.AwardPointsAsync(
                entry.StudentId, AttendancePoints, PointReason.AttendancePresent,
                nameof(global::MonsaEdu.Domain.Entities.LiveSession), request.LiveSessionId, cancellationToken);
        }

        return Unit.Value;
    }
}
