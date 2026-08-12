using MediatR;
using FluentValidation;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Admin.Commands.CreateGovernorate;

public record CreateGovernorateCommand(string Name) : IRequest<int>, ICacheInvalidatingCommand
{
    public string[] CacheKeysToInvalidate => ["lookups:governorates"];
}

public class CreateGovernorateCommandValidator : AbstractValidator<CreateGovernorateCommand>
{
    public CreateGovernorateCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}

public class CreateGovernorateCommandHandler : IRequestHandler<CreateGovernorateCommand, int>
{
    private readonly IApplicationDbContext _db;

    public CreateGovernorateCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(CreateGovernorateCommand request, CancellationToken cancellationToken)
    {
        var governorate = new Governorate { Name = request.Name };
        _db.Governorates.Add(governorate);
        await _db.SaveChangesAsync(cancellationToken);
        return governorate.Id;
    }
}
