using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Admin.Commands.DeleteCenter;

public record DeleteCenterCommand(int Id) : IRequest<Unit>, ICacheInvalidatingCommand
{
    public string[] CacheKeysToInvalidate => ["lookups:centers:*"];
}

public class DeleteCenterCommandHandler : IRequestHandler<DeleteCenterCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public DeleteCenterCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(DeleteCenterCommand request, CancellationToken cancellationToken)
    {
        var center = await _db.Centers.FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Center), request.Id);

        _db.Centers.Remove(center);
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
