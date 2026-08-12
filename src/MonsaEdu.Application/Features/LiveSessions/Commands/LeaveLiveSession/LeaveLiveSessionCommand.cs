using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.LiveSessions.Commands.LeaveLiveSession;

public record LeaveLiveSessionCommand(int LiveSessionId, int StudentId) : IRequest<Unit>;

public class LeaveLiveSessionCommandHandler : IRequestHandler<LeaveLiveSessionCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public LeaveLiveSessionCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(LeaveLiveSessionCommand request, CancellationToken cancellationToken)
    {
        var attendance = await _db.LiveSessionAttendances.FirstOrDefaultAsync(a =>
            a.LiveSessionId == request.LiveSessionId && a.StudentId == request.StudentId, cancellationToken)
            ?? throw new NotFoundException("LiveSessionAttendance", request.LiveSessionId);

        attendance.LeftAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
