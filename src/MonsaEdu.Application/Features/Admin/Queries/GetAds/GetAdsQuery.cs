using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Admin.Queries.GetAds;

public record GetAdsQuery : IRequest<List<AdItemDto>>;

public record AdItemDto(
    int Id, string Title, string? ImageUrl, string? LinkUrl, bool IsActive,
    int DisplayOrder, DateTime? StartDate, DateTime? EndDate);

public class GetAdsQueryHandler : IRequestHandler<GetAdsQuery, List<AdItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetAdsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<AdItemDto>> Handle(GetAdsQuery request, CancellationToken cancellationToken)
    {
        return await _db.Advertisements
            .OrderBy(a => a.DisplayOrder)
            .Select(a => new AdItemDto(a.Id, a.Title, a.ImageUrl, a.LinkUrl, a.IsActive, a.DisplayOrder, a.StartDate, a.EndDate))
            .ToListAsync(cancellationToken);
    }
}
