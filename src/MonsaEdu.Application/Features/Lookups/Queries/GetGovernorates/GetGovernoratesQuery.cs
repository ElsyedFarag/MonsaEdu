using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Lookups.Queries.GetGovernorates;

// بيانات شبه ثابتة (المحافظات مش بتتغيّر إلا نادرًا من لوحة السوبر أدمن) - مرشّح مثالي للكاش
// الموزّع. راجع Admin/Commands/*Governorate لإبطال الكاش ده عند أي تعديل.
public record GetGovernoratesQuery : IRequest<List<GovernorateDto>>, ICacheableQuery
{
    public string? CacheKey => "lookups:governorates";
}

public record GovernorateDto(int Id, string Name);

public class GetGovernoratesQueryHandler : IRequestHandler<GetGovernoratesQuery, List<GovernorateDto>>
{
    private readonly IApplicationDbContext _db;

    public GetGovernoratesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<GovernorateDto>> Handle(GetGovernoratesQuery request, CancellationToken cancellationToken)
    {
        return await _db.Governorates
            .OrderBy(g => g.Name)
            .Select(g => new GovernorateDto(g.Id, g.Name))
            .ToListAsync(cancellationToken);
    }
}
