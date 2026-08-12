using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Home.Queries.GetFeaturedTeachers;

// المدرسين المميزين للصفحة الرئيسية - مُرتّبين حسب متوسط التقييم (المدرسين اللي عندهم تقييمات الأول)
// وبعدين حسب عدد المواد المنشورة، عشان مدرس جديد كويس لسه ماخدش تقييمات يظهر برضو مش يختفي تمامًا
//
// أكتر Endpoint متوقّع زيارات عليه في التطبيق كله (الصفحة الرئيسية) وبيعمل استعلامات Aggregate
// (Average/Count) على كل مدرس - مرشّح واضح للكاش الموزّع. بيتبطّل تلقائيًا عند أي تقييم جديد
// (راجع CreateOrUpdateReviewCommand) عشان متوسط التقييم يفضل محدّث بسرعة معقولة
public record GetFeaturedTeachersQuery(int Take = 6) : IRequest<List<FeaturedTeacherDto>>, ICacheableQuery
{
    public string? CacheKey => $"home:featured-teachers:{Take}";
}

public record FeaturedTeacherDto(int TeacherId, string FullName, string? Bio, string? ProfileImageUrl, double? AverageRating, int ReviewsCount, int CoursesCount);

public class GetFeaturedTeachersQueryHandler : IRequestHandler<GetFeaturedTeachersQuery, List<FeaturedTeacherDto>>
{
    private readonly IApplicationDbContext _db;

    public GetFeaturedTeachersQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<FeaturedTeacherDto>> Handle(GetFeaturedTeachersQuery request, CancellationToken cancellationToken)
    {
        var teachers = await _db.Teachers
            .Where(t => t.IsApproved)
            .Select(t => new
            {
                t.Id,
                t.User.FullName,
                t.Bio,
                t.User.ProfileImageUrl,
                CoursesCount = t.Courses.Count(c => c.IsPublished),
                ReviewsCount = _db.Reviews.Count(r => r.TeacherId == t.Id),
                AverageRating = _db.Reviews.Where(r => r.TeacherId == t.Id).Average(r => (double?)r.Rating)
            })
            .Where(t => t.CoursesCount > 0)
            .OrderByDescending(t => t.AverageRating ?? 0)
            .ThenByDescending(t => t.CoursesCount)
            .Take(request.Take)
            .ToListAsync(cancellationToken);

        return teachers
            .Select(t => new FeaturedTeacherDto(t.Id, t.FullName, t.Bio, t.ProfileImageUrl, t.AverageRating, t.ReviewsCount, t.CoursesCount))
            .ToList();
    }
}
