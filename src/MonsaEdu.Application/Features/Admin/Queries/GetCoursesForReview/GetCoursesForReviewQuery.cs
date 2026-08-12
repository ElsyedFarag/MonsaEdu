using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Admin.Queries.GetCoursesForReview;

// بعكس GetCoursesQuery العام (اللي بيعرض المواد المنشورة بس للطلاب)، الاستعلام ده بيرجّع كل المواد
// للإدارة عشان تقدر تراجعها وتوافق على نشرها. IsPublished=false تعني "قيد المراجعة".
public record GetCoursesForReviewQuery(bool? PendingOnly) : IRequest<List<CourseForReviewDto>>;

public record CourseForReviewDto(
    int Id, string Title, string TeacherName, string SubjectName, string GradeName,
    decimal Price, int LessonsCount, bool IsPublished, DateTime CreatedAt);

public class GetCoursesForReviewQueryHandler : IRequestHandler<GetCoursesForReviewQuery, List<CourseForReviewDto>>
{
    private readonly IApplicationDbContext _db;

    public GetCoursesForReviewQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<CourseForReviewDto>> Handle(GetCoursesForReviewQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Courses
            .Include(c => c.Teacher).ThenInclude(t => t.User)
            .Include(c => c.Subject)
            .Include(c => c.Grade)
            .Include(c => c.Lessons)
            .AsQueryable();

        if (request.PendingOnly == true)
            query = query.Where(c => !c.IsPublished);

        return await query
            .OrderBy(c => c.IsPublished) // قيد المراجعة (false) تظهر الأول
            .ThenByDescending(c => c.CreatedAt)
            .Select(c => new CourseForReviewDto(
                c.Id, c.Title, c.Teacher.User.FullName, c.Subject.Name, c.Grade.Name,
                c.Price, c.Lessons.Count, c.IsPublished, c.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
