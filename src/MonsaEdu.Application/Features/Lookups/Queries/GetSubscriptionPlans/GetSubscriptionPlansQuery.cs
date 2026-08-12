using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Lookups.Queries.GetSubscriptionPlans;

public record GetSubscriptionPlansQuery : IRequest<List<SubscriptionPlanDto>>, ICacheableQuery
{
    public string? CacheKey => "lookups:subscription-plans";
}

public record SubscriptionPlanDto(int Id, string Name, int DurationMonths);

public class GetSubscriptionPlansQueryHandler : IRequestHandler<GetSubscriptionPlansQuery, List<SubscriptionPlanDto>>
{
    private readonly IApplicationDbContext _db;

    public GetSubscriptionPlansQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<SubscriptionPlanDto>> Handle(GetSubscriptionPlansQuery request, CancellationToken cancellationToken)
    {
        return await _db.SubscriptionPlans
            .OrderBy(p => p.DurationMonths)
            .Select(p => new SubscriptionPlanDto(p.Id, p.Name, p.DurationMonths))
            .ToListAsync(cancellationToken);
    }
}
