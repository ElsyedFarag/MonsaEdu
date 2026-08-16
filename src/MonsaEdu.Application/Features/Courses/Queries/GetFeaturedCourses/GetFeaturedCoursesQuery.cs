using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Courses.Queries.GetFeaturedCourses;

// "الأكثر طلبًا" - بيرتّب المواد المنشورة بعدد الاشتراكات الكلي (كل الحالات: نشط/منتهي/ملغي)،
// لأن ده مؤشر شعبية تراكمي حقيقي (مادة اشترك فيها 500 طالب على مدار السنة لسه أشهر من مادة
// جديدة عندها 10 اشتراكات نشطة بس)، مش لقطة لحظية لعدد المشتركين النشطين دلوقتي بس
public record GetFeaturedCoursesQuery(int Count = 6) : IRequest<List<FeaturedCourseDto>>;

public record FeaturedCourseDto(
    int Id, string Title, decimal Price, string? CoverImageUrl,
    string TeacherName, string SubjectName, string GradeName,
    double AverageRating, int ReviewsCount, int SubscribersCount);

public class GetFeaturedCoursesQueryHandler : IRequestHandler<GetFeaturedCoursesQuery, List<FeaturedCourseDto>>
{
    private readonly IApplicationDbContext _db;

    public GetFeaturedCoursesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<FeaturedCourseDto>> Handle(GetFeaturedCoursesQuery request, CancellationToken cancellationToken)
    {
        return await _db.Courses
            .Include(c => c.Teacher).ThenInclude(t => t.User)
            .Include(c => c.Subject)
            .Include(c => c.Grade)
            .Where(c => c.IsPublished)
            // بنستبعد المواد اللي مالهاش أي اشتراك خالص من "الأكثر طلبًا" - مادة صفر اشتراكات
            // مش "مميزة" حتى لو كانت أول مادة اتنشرت في المنصة، وعرضها هنا ممكن يوهم الزائر
            // إنها شعبية وهي مش كده
            .Where(c => _db.Subscriptions.Any(s => s.CourseId == c.Id))
            .OrderByDescending(c => _db.Subscriptions.Count(s => s.CourseId == c.Id))
            .ThenByDescending(c => c.CreatedAt)
            .Take(request.Count)
            .Select(c => new FeaturedCourseDto(
                c.Id, c.Title, c.Price, c.CoverImageUrl,
                c.Teacher.User.FullName, c.Subject.Name, c.Grade.Name,
                c.Reviews.Count == 0 ? 0 : Math.Round(c.Reviews.Average(r => (double)r.Rating), 1),
                c.Reviews.Count,
                _db.Subscriptions.Count(s => s.CourseId == c.Id)))
            .ToListAsync(cancellationToken);
    }
}
