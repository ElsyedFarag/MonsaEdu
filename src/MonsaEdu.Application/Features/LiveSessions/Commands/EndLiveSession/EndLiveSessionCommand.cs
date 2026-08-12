using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.LiveSessions.Commands.EndLiveSession;

// إنهاء البث + تسجيل رابط التسجيل + توليد سجل حضور نهائي لكل الطلاب المشتركين في المادة
public record EndLiveSessionCommand(int LiveSessionId, int TeacherId, string? RecordingUrl) : IRequest<Unit>;

public class EndLiveSessionCommandValidator : AbstractValidator<EndLiveSessionCommand>
{
    public EndLiveSessionCommandValidator()
    {
        RuleFor(x => x.LiveSessionId).GreaterThan(0);
    }
}

public class EndLiveSessionCommandHandler : IRequestHandler<EndLiveSessionCommand, Unit>
{
    private const int LateThresholdMinutes = 10;

    // نقاط تحفيز على الحضور الفعلي (Present بس - مش Late/Absent) - راجع GamificationService
    private const int AttendancePoints = 5;

    private readonly IApplicationDbContext _db;
    private readonly IGamificationService _gamification;

    public EndLiveSessionCommandHandler(IApplicationDbContext db, IGamificationService gamification)
    {
        _db = db;
        _gamification = gamification;
    }

    public async Task<Unit> Handle(EndLiveSessionCommand request, CancellationToken cancellationToken)
    {
        var session = await _db.LiveSessions
            .Include(s => s.Attendances)
            .FirstOrDefaultAsync(s => s.Id == request.LiveSessionId, cancellationToken)
            ?? throw new NotFoundException(nameof(LiveSession), request.LiveSessionId);

        if (session.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        session.Status = LiveSessionStatus.Ended;
        session.RecordingUrl = request.RecordingUrl;

        var now = DateTime.UtcNow;
        var subscribedStudentIds = await _db.Subscriptions
            .Where(s => s.CourseId == session.CourseId && s.Status == SubscriptionStatus.Active
                        && s.StartDate <= now && s.EndDate >= now)
            .Select(s => s.StudentId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var presentStudentIds = new List<int>();

        foreach (var studentId in subscribedStudentIds)
        {
            var attendance = session.Attendances.FirstOrDefault(a => a.StudentId == studentId);

            var status = attendance?.JoinedAt switch
            {
                null => AttendanceStatus.Absent,
                var joinedAt when joinedAt.Value > session.ScheduledAt.AddMinutes(LateThresholdMinutes) => AttendanceStatus.Late,
                _ => AttendanceStatus.Present
            };

            _db.Attendances.Add(new MonsaEdu.Domain.Entities.Attendance
            {
                StudentId = studentId,
                LiveSessionId = session.Id,
                Status = status,
                RecordedAt = now
            });

            if (status == AttendanceStatus.Present)
                presentStudentIds.Add(studentId);
        }

        await _db.SaveChangesAsync(cancellationToken);

        // مرجع النقاط هنا هو البث نفسه (LiveSession) مش سجل الحضور - عشان المرجع يكون معروف
        // قبل الحفظ، ولأن دمج (StudentId + Reason + LiveSessionId) فريد بالفعل لمنع التكرار
        foreach (var studentId in presentStudentIds)
        {
            await _gamification.AwardPointsAsync(
                studentId, AttendancePoints, PointReason.AttendancePresent,
                nameof(LiveSession), session.Id, cancellationToken);
        }

        return Unit.Value;
    }
}
