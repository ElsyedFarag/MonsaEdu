using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Admin.Commands.DeleteGovernorate;

public record DeleteGovernorateCommand(int Id) : IRequest<Unit>, ICacheInvalidatingCommand
{
    public string[] CacheKeysToInvalidate => ["lookups:governorates", "lookups:centers:*"];
}

public class DeleteGovernorateCommandHandler : IRequestHandler<DeleteGovernorateCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public DeleteGovernorateCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(DeleteGovernorateCommand request, CancellationToken cancellationToken)
    {
        var governorate = await _db.Governorates.FirstOrDefaultAsync(g => g.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Governorate), request.Id);

        var hasCenters = await _db.Centers.AnyAsync(c => c.GovernorateId == request.Id, cancellationToken);
        if (hasCenters)
            throw new ConflictException("لا يمكن حذف المحافظة لوجود مراكز مرتبطة بيها. احذف المراكز الأول.");

        _db.Governorates.Remove(governorate);
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
