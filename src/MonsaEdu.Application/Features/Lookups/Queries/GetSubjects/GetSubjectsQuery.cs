using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Lookups.Queries.GetSubjects;

public record GetSubjectsQuery(int? GradeId) : IRequest<List<SubjectDto>>, ICacheableQuery
{
    public string? CacheKey => $"lookups:subjects:{GradeId?.ToString() ?? "all"}";
}

public record SubjectDto(int Id, string Name, int GradeId);

public class GetSubjectsQueryHandler : IRequestHandler<GetSubjectsQuery, List<SubjectDto>>
{
    private readonly IApplicationDbContext _db;

    public GetSubjectsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<SubjectDto>> Handle(GetSubjectsQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Subjects.AsQueryable();
        if (request.GradeId.HasValue) query = query.Where(s => s.GradeId == request.GradeId);

        return await query
            .OrderBy(s => s.Name)
            .Select(s => new SubjectDto(s.Id, s.Name, s.GradeId))
            .ToListAsync(cancellationToken);
    }
}
