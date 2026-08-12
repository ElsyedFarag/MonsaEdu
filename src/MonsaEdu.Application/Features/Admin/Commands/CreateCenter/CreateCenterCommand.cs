using MediatR;
using FluentValidation;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Admin.Commands.CreateCenter;

public record CreateCenterCommand(int GovernorateId, string Name) : IRequest<int>, ICacheInvalidatingCommand
{
    // "*" عشان الكاش متخزّن لكل GovernorateId على حدة (راجع GetCentersQuery)
    public string[] CacheKeysToInvalidate => ["lookups:centers:*"];
}

public class CreateCenterCommandValidator : AbstractValidator<CreateCenterCommand>
{
    public CreateCenterCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.GovernorateId).GreaterThan(0);
    }
}

public class CreateCenterCommandHandler : IRequestHandler<CreateCenterCommand, int>
{
    private readonly IApplicationDbContext _db;

    public CreateCenterCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(CreateCenterCommand request, CancellationToken cancellationToken)
    {
        var center = new Center { GovernorateId = request.GovernorateId, Name = request.Name };
        _db.Centers.Add(center);
        await _db.SaveChangesAsync(cancellationToken);
        return center.Id;
    }
}
