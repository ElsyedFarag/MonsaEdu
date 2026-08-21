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
        if (request.GradeId.HasValue)
        {
            return await _db.Subjects
                .Where(s => s.GradeId == request.GradeId)
                .OrderBy(s => s.Name)
                .Select(s => new SubjectDto(s.Id, s.Name, s.GradeId))
                .ToListAsync(cancellationToken);
        }

        // لما مفيش مرحلة محددة (فلتر "كل المراحل")، نفس اسم المادة بيتكرر لعدة صفوف مختلفة
        // (صف واحد لكل مرحلة دراسية بيا الـGradeId مختلف)، فبنرجّع اسم واحد فريد لكل مادة عشان
        // الدروب داون منيجيش فيها تكرار. بنمثّل كل مجموعة بأقل GradeId (أول مرحلة بتدرّس المادة دي)
        // - الفلترة الفعلية للكورسات بيا الاسم مش الـId، راجع GetCoursesQuery
        return await _db.Subjects
            .GroupBy(s => s.Name)
            .Select(g => new SubjectDto(g.Min(s => s.Id), g.Key, g.Min(s => s.GradeId)))
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }
}
