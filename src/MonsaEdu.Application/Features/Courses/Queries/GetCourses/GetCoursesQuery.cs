using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Courses.Queries.GetCourses;

// دعم الفلترة بالمرحلة والمادة والمدرّس، بالإضافة لبحث نصي حر بعنوان المادة/وصفها/اسم المدرّس
public record GetCoursesQuery(int? GradeId, int? SubjectId, int? TeacherId, string? Search, int Page = 1, int PageSize = 20)
    : IRequest<List<CourseListItemDto>>;

public record CourseListItemDto(
    int Id, string Title, decimal Price, string? CoverImageUrl,
    string TeacherName, string SubjectName, string GradeName, bool IsPublished,
    double AverageRating, int ReviewsCount);

public class GetCoursesQueryHandler : IRequestHandler<GetCoursesQuery, List<CourseListItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetCoursesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<CourseListItemDto>> Handle(GetCoursesQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Courses
            .Include(c => c.Teacher).ThenInclude(t => t.User)
            .Include(c => c.Subject)
            .Include(c => c.Grade)
            .Where(c => c.IsPublished)
            .AsQueryable();

        if (request.GradeId.HasValue) query = query.Where(c => c.GradeId == request.GradeId);

        if (request.SubjectId.HasValue)
        {
            if (request.GradeId.HasValue)
            {
                // في وجود فلتر مرحلة، الـSubjectId جاي من دروب داون محمّل خصيصًا لهذه المرحلة، فمطابقة
                // الـId مباشرة كافية وصحيحة
                query = query.Where(c => c.SubjectId == request.SubjectId);
            }
            else
            {
                // في وضع "كل المراحل" الدروب داون بيرجّع اسم مادة واحد ممثّلًا بـId مرحلة واحدة بس
                // (راجع GetSubjectsQuery)، فلازم نطابق بالاسم عشان نلاقي كورسات المادة دي في كل
                // المراحل مش بس في المرحلة اللي الـId التمثيلي تبعها
                var subjectName = await _db.Subjects
                    .Where(s => s.Id == request.SubjectId)
                    .Select(s => s.Name)
                    .FirstOrDefaultAsync(cancellationToken);

                query = subjectName != null
                    ? query.Where(c => c.Subject.Name == subjectName)
                    : query.Where(c => c.SubjectId == request.SubjectId);
            }
        }

        if (request.TeacherId.HasValue) query = query.Where(c => c.TeacherId == request.TeacherId);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            // بحث حر بعنوان المادة أو وصفها أو اسم المدرّس - LIKE بيبقى Case-Insensitive تلقائيًا
            // مع الـ Collation الافتراضي لـ SQL Server، فمحتاجينش نعمل ToLower() يدوي
            var term = $"%{request.Search.Trim()}%";
            query = query.Where(c =>
                EF.Functions.Like(c.Title, term) ||
                (c.Description != null && EF.Functions.Like(c.Description, term)) ||
                EF.Functions.Like(c.Teacher.User.FullName, term));
        }

        return await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(c => new CourseListItemDto(
                c.Id, c.Title, c.Price, c.CoverImageUrl,
                c.Teacher.User.FullName, c.Subject.Name, c.Grade.Name, c.IsPublished,
                c.Reviews.Count == 0 ? 0 : Math.Round(c.Reviews.Average(r => (double)r.Rating), 1),
                c.Reviews.Count))
            .ToListAsync(cancellationToken);
    }
}
