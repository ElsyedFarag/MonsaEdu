using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Lookups.Queries.GetGrades;

public record GetGradesQuery : IRequest<List<GradeDto>>, ICacheableQuery
{
    public string? CacheKey => "lookups:grades";
}

public record GradeDto(int Id, string Name, int Level);

public class GetGradesQueryHandler : IRequestHandler<GetGradesQuery, List<GradeDto>>
{
    private readonly IApplicationDbContext _db;

    public GetGradesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<GradeDto>> Handle(GetGradesQuery request, CancellationToken cancellationToken)
    {
        return await _db.Grades
            .OrderBy(g => g.Level)
            .Select(g => new GradeDto(g.Id, g.Name, g.Level))
            .ToListAsync(cancellationToken);
    }
}
