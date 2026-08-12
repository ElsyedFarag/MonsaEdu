using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Lookups.Queries.GetCenters;

public record GetCentersQuery(int GovernorateId) : IRequest<List<CenterDto>>, ICacheableQuery
{
    public string? CacheKey => $"lookups:centers:{GovernorateId}";
}

public record CenterDto(int Id, string Name);

public class GetCentersQueryHandler : IRequestHandler<GetCentersQuery, List<CenterDto>>
{
    private readonly IApplicationDbContext _db;

    public GetCentersQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<CenterDto>> Handle(GetCentersQuery request, CancellationToken cancellationToken)
    {
        return await _db.Centers
            .Where(c => c.GovernorateId == request.GovernorateId)
            .OrderBy(c => c.Name)
            .Select(c => new CenterDto(c.Id, c.Name))
            .ToListAsync(cancellationToken);
    }
}
