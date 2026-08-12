using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Lookups.Queries.GetActiveAds;

// مدة كاش أقصر من باقي الـ Lookups (5 دقايق بدل 15 الافتراضية) لأن الإعلانات بتعتمد على
// StartDate/EndDate وقت التنفيذ - عشان إعلان انتهى معاده ميفضلش ظاهر لمدة طويلة من الكاش القديم
public record GetActiveAdsQuery : IRequest<List<ActiveAdDto>>, ICacheableQuery
{
    public string? CacheKey => "lookups:ads:active";
    public TimeSpan? Expiration => TimeSpan.FromMinutes(5);
}

public record ActiveAdDto(int Id, string Title, string? ImageUrl, string? LinkUrl);

public class GetActiveAdsQueryHandler : IRequestHandler<GetActiveAdsQuery, List<ActiveAdDto>>
{
    private readonly IApplicationDbContext _db;

    public GetActiveAdsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<ActiveAdDto>> Handle(GetActiveAdsQuery request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        return await _db.Advertisements
            .Where(a => a.IsActive && (a.StartDate == null || a.StartDate <= now) && (a.EndDate == null || a.EndDate >= now))
            .OrderBy(a => a.DisplayOrder)
            .Select(a => new ActiveAdDto(a.Id, a.Title, a.ImageUrl, a.LinkUrl))
            .ToListAsync(cancellationToken);
    }
}
