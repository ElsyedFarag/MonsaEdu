using MediatR;
using FluentValidation;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Admin.Commands.CreateAd;

public record CreateAdCommand(
    string Title, string? ImageUrl, string? LinkUrl, bool IsActive,
    int DisplayOrder, DateTime? StartDate, DateTime? EndDate) : IRequest<int>, ICacheInvalidatingCommand
{
    public string[] CacheKeysToInvalidate => ["lookups:ads:active"];
}

public class CreateAdCommandValidator : AbstractValidator<CreateAdCommand>
{
    public CreateAdCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ImageUrl).MaximumLength(500);
        RuleFor(x => x.LinkUrl).MaximumLength(500);
        RuleFor(x => x)
            .Must(x => x.EndDate is null || x.StartDate is null || x.EndDate >= x.StartDate)
            .WithMessage("تاريخ الانتهاء لازم يكون بعد تاريخ البداية.");
    }
}

public class CreateAdCommandHandler : IRequestHandler<CreateAdCommand, int>
{
    private readonly IApplicationDbContext _db;

    public CreateAdCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(CreateAdCommand request, CancellationToken cancellationToken)
    {
        var ad = new Advertisement
        {
            Title = request.Title,
            ImageUrl = request.ImageUrl,
            LinkUrl = request.LinkUrl,
            IsActive = request.IsActive,
            DisplayOrder = request.DisplayOrder,
            StartDate = request.StartDate,
            EndDate = request.EndDate
        };

        _db.Advertisements.Add(ad);
        await _db.SaveChangesAsync(cancellationToken);

        return ad.Id;
    }
}
