using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Gamification.Queries.GetAllBadges;

// كتالوج كل الشارات المتاحة على المنصة (نشطة بس) - عام، مش مرتبط بطالب معيّن. مفيد لصفحة
// "كل الشارات" اللي بتحفّز الطالب يشوف إيه اللي لسه قدامه حتى قبل ما يعمل أي حساب
public record GetAllBadgesQuery : IRequest<List<BadgeDto>>;

public record BadgeDto(int Id, string Code, string NameAr, string DescriptionAr, string IconEmoji, string CriteriaType, int Threshold);

public class GetAllBadgesQueryHandler : IRequestHandler<GetAllBadgesQuery, List<BadgeDto>>
{
    private readonly IApplicationDbContext _db;

    public GetAllBadgesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<BadgeDto>> Handle(GetAllBadgesQuery request, CancellationToken cancellationToken)
    {
        return await _db.Badges
            .Where(b => b.IsActive)
            .OrderBy(b => b.DisplayOrder)
            .Select(b => new BadgeDto(b.Id, b.Code, b.NameAr, b.DescriptionAr, b.IconEmoji, b.CriteriaType.ToString(), b.Threshold))
            .ToListAsync(cancellationToken);
    }
}
