using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Sitemap.Queries.GetSitemapData;

// بيانات كل المواد المنشورة والمدرسين المعتمدين (id + آخر تعديل) اللازمة لبناء sitemap.xml
// ديناميكي - راجع SitemapController في الباك اند اللي بيستهلك الـ Query ده مباشرة.
// نتيجة الاستعلام دي مرشّحة قوية للكاش (زي باقي Lookups بطيئة التغيير): محتواها بيتغيّر بس
// لما مادة جديدة تتنشر/تتحدّث أو مدرس جديد يتعتمد، مش في كل طلب.
public record GetSitemapDataQuery : IRequest<SitemapDataDto>, ICacheableQuery
{
    public string? CacheKey => "sitemap:data";
}

public record SitemapEntryDto(int Id, DateTime LastModified);

public record SitemapDataDto(List<SitemapEntryDto> Courses, List<SitemapEntryDto> Teachers);

public class GetSitemapDataQueryHandler : IRequestHandler<GetSitemapDataQuery, SitemapDataDto>
{
    private readonly IApplicationDbContext _db;

    public GetSitemapDataQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<SitemapDataDto> Handle(GetSitemapDataQuery request, CancellationToken cancellationToken)
    {
        var courses = await _db.Courses
            .Where(c => c.IsPublished)
            .Select(c => new SitemapEntryDto(c.Id, c.UpdatedAt ?? c.CreatedAt))
            .ToListAsync(cancellationToken);

        // نفس شرط "مدرس ظاهر فعليًا" المستخدم في GetFeaturedTeachersQuery: معتمد وعنده على
        // الأقل مادة منشورة واحدة - مفيش داعي نضيف مدرس لسه معندوش أي محتوى عام للـ sitemap
        var teachers = await _db.Teachers
            .Where(t => t.IsApproved && t.Courses.Any(c => c.IsPublished))
            .Select(t => new SitemapEntryDto(t.Id, t.UpdatedAt ?? t.CreatedAt))
            .ToListAsync(cancellationToken);

        return new SitemapDataDto(courses, teachers);
    }
}
