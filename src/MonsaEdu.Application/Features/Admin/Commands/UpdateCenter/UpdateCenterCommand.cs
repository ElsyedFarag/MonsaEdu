using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Admin.Commands.UpdateCenter;

public record UpdateCenterCommand(int Id, int GovernorateId, string Name) : IRequest<Unit>, ICacheInvalidatingCommand
{
    public string[] CacheKeysToInvalidate => ["lookups:centers:*"];
}

public class UpdateCenterCommandValidator : AbstractValidator<UpdateCenterCommand>
{
    public UpdateCenterCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.GovernorateId).GreaterThan(0);
    }
}

public class UpdateCenterCommandHandler : IRequestHandler<UpdateCenterCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public UpdateCenterCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(UpdateCenterCommand request, CancellationToken cancellationToken)
    {
        var center = await _db.Centers.FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Center), request.Id);

        center.Name = request.Name;
        center.GovernorateId = request.GovernorateId;
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
