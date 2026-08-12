using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Admin.Commands.DeleteAd;

public record DeleteAdCommand(int Id) : IRequest<Unit>, ICacheInvalidatingCommand
{
    public string[] CacheKeysToInvalidate => ["lookups:ads:active"];
}

public class DeleteAdCommandHandler : IRequestHandler<DeleteAdCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public DeleteAdCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(DeleteAdCommand request, CancellationToken cancellationToken)
    {
        var ad = await _db.Advertisements.FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Advertisement), request.Id);

        _db.Advertisements.Remove(ad);
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
