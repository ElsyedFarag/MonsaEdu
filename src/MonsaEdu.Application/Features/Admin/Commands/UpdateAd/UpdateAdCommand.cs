using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Admin.Commands.UpdateAd;

public record UpdateAdCommand(
    int Id, string Title, string? ImageUrl, string? LinkUrl, bool IsActive,
    int DisplayOrder, DateTime? StartDate, DateTime? EndDate) : IRequest<Unit>, ICacheInvalidatingCommand
{
    public string[] CacheKeysToInvalidate => ["lookups:ads:active"];
}

public class UpdateAdCommandValidator : AbstractValidator<UpdateAdCommand>
{
    public UpdateAdCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ImageUrl).MaximumLength(500);
        RuleFor(x => x.LinkUrl).MaximumLength(500);
        RuleFor(x => x)
            .Must(x => x.EndDate is null || x.StartDate is null || x.EndDate >= x.StartDate)
            .WithMessage("تاريخ الانتهاء لازم يكون بعد تاريخ البداية.");
    }
}

public class UpdateAdCommandHandler : IRequestHandler<UpdateAdCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public UpdateAdCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(UpdateAdCommand request, CancellationToken cancellationToken)
    {
        var ad = await _db.Advertisements.FirstOrDefaultAsync(a => a.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Advertisement), request.Id);

        ad.Title = request.Title;
        ad.ImageUrl = request.ImageUrl;
        ad.LinkUrl = request.LinkUrl;
        ad.IsActive = request.IsActive;
        ad.DisplayOrder = request.DisplayOrder;
        ad.StartDate = request.StartDate;
        ad.EndDate = request.EndDate;

        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
