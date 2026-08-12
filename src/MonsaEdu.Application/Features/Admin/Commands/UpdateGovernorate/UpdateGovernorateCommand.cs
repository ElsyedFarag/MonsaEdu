using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Admin.Commands.UpdateGovernorate;

public record UpdateGovernorateCommand(int Id, string Name) : IRequest<Unit>, ICacheInvalidatingCommand
{
    public string[] CacheKeysToInvalidate => ["lookups:governorates"];
}

public class UpdateGovernorateCommandValidator : AbstractValidator<UpdateGovernorateCommand>
{
    public UpdateGovernorateCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
    }
}

public class UpdateGovernorateCommandHandler : IRequestHandler<UpdateGovernorateCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public UpdateGovernorateCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(UpdateGovernorateCommand request, CancellationToken cancellationToken)
    {
        var governorate = await _db.Governorates.FirstOrDefaultAsync(g => g.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Governorate), request.Id);

        governorate.Name = request.Name;
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
