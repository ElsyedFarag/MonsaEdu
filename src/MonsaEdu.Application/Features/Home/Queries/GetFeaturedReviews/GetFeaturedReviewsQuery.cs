using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Home.Queries.GetFeaturedReviews;

// أحدث التقييمات الإيجابية (4 نجوم فأكتر) اللي معاها تعليق فعلي - للصفحة الرئيسية كـ"آراء الطلاب"
public record GetFeaturedReviewsQuery(int Take = 6) : IRequest<List<FeaturedReviewDto>>, ICacheableQuery
{
    public string? CacheKey => $"home:featured-reviews:{Take}";
}

public record FeaturedReviewDto(string StudentName, string CourseTitle, string TeacherName, short Rating, string Comment);

public class GetFeaturedReviewsQueryHandler : IRequestHandler<GetFeaturedReviewsQuery, List<FeaturedReviewDto>>
{
    private readonly IApplicationDbContext _db;

    public GetFeaturedReviewsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<FeaturedReviewDto>> Handle(GetFeaturedReviewsQuery request, CancellationToken cancellationToken)
    {
        return await _db.Reviews
            .Where(r => r.Rating >= 4 && r.Comment != null && r.Comment != "")
            .OrderByDescending(r => r.CreatedAt)
            .Take(request.Take)
            .Select(r => new FeaturedReviewDto(r.Student.User.FullName, r.Course.Title, r.Teacher.User.FullName, r.Rating, r.Comment!))
            .ToListAsync(cancellationToken);
    }
}
