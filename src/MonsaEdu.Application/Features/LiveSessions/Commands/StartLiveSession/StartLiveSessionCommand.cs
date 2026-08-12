using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.LiveSessions.Commands.StartLiveSession;

public record StartLiveSessionCommand(int LiveSessionId, int TeacherId) : IRequest<Unit>;

public class StartLiveSessionCommandHandler : IRequestHandler<StartLiveSessionCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public StartLiveSessionCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(StartLiveSessionCommand request, CancellationToken cancellationToken)
    {
        var session = await _db.LiveSessions.FirstOrDefaultAsync(
            s => s.Id == request.LiveSessionId, cancellationToken)
            ?? throw new NotFoundException(nameof(LiveSession), request.LiveSessionId);

        if (session.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        if (session.Status != LiveSessionStatus.Scheduled)
            throw new ConflictException("لا يمكن بدء هذا البث في حالته الحالية.");

        session.Status = LiveSessionStatus.Live;
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
