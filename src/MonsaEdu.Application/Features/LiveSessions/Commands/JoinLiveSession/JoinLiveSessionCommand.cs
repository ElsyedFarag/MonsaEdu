using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.LiveSessions.Commands.JoinLiveSession;

// انضمام الطالب للبث - بيتأكد إن عنده اشتراك فعّال في المادة قبل ما يسمحله
public record JoinLiveSessionCommand(int LiveSessionId, int StudentId) : IRequest<JoinLiveSessionResult>;

public record JoinLiveSessionResult(string? MeetingUrl);

public class JoinLiveSessionCommandHandler : IRequestHandler<JoinLiveSessionCommand, JoinLiveSessionResult>
{
    private readonly IApplicationDbContext _db;

    public JoinLiveSessionCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<JoinLiveSessionResult> Handle(JoinLiveSessionCommand request, CancellationToken cancellationToken)
    {
        var session = await _db.LiveSessions.FirstOrDefaultAsync(
            s => s.Id == request.LiveSessionId, cancellationToken)
            ?? throw new NotFoundException(nameof(LiveSession), request.LiveSessionId);

        if (session.Status != LiveSessionStatus.Live)
            throw new ConflictException("هذا البث غير متاح للانضمام الآن.");

        var now = DateTime.UtcNow;
        var hasActiveSubscription = await _db.Subscriptions.AnyAsync(s =>
            s.StudentId == request.StudentId &&
            s.CourseId == session.CourseId &&
            s.Status == SubscriptionStatus.Active &&
            s.StartDate <= now && s.EndDate >= now, cancellationToken);

        if (!hasActiveSubscription)
            throw new ForbiddenAccessException();

        var attendance = await _db.LiveSessionAttendances.FirstOrDefaultAsync(a =>
            a.LiveSessionId == request.LiveSessionId && a.StudentId == request.StudentId, cancellationToken);

        if (attendance is null)
        {
            _db.LiveSessionAttendances.Add(new LiveSessionAttendance
            {
                LiveSessionId = request.LiveSessionId,
                StudentId = request.StudentId,
                JoinedAt = now
            });
        }
        else if (attendance.JoinedAt is null)
        {
            attendance.JoinedAt = now;
        }

        await _db.SaveChangesAsync(cancellationToken);

        return new JoinLiveSessionResult(session.MeetingUrl);
    }
}
