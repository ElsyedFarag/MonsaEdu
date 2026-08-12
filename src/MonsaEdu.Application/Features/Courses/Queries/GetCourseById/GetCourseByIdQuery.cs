using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Courses.Queries.GetCourseById;

public record GetCourseByIdQuery(int CourseId, int? RequesterTeacherId = null, bool IsPrivilegedStaff = false) : IRequest<CourseDetailsDto>;

public record LessonDto(int Id, string Title, int? DurationSeconds, int OrderIndex, bool IsFreePreview);

public record CourseDetailsDto(
    int Id, string Title, string? Description, string? CoverImageUrl, decimal Price,
    int TeacherId, string TeacherName, int SubjectId, string SubjectName, int GradeId, string GradeName,
    bool IsPublished, double AverageRating, int ReviewsCount,
    List<LessonDto> Lessons);

public class GetCourseByIdQueryHandler : IRequestHandler<GetCourseByIdQuery, CourseDetailsDto>
{
    private readonly IApplicationDbContext _db;

    public GetCourseByIdQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CourseDetailsDto> Handle(GetCourseByIdQuery request, CancellationToken cancellationToken)
    {
        var course = await _db.Courses
            .Include(c => c.Teacher).ThenInclude(t => t.User)
            .Include(c => c.Subject)
            .Include(c => c.Grade)
            .Include(c => c.Lessons)
            .Include(c => c.Reviews)
            .FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken)
            ?? throw new NotFoundException(nameof(Course), request.CourseId);

        // دورة غير منشورة (مسودة) لازم تفضل مخفية عن أي زائر عادي - يشوفها بس صاحبها (المدرس) أو الإدارة.
        // بنرجع NotFound بدل Forbidden عشان منسربش حتى وجودها لحد مالوش صلاحية أصلًا.
        if (!course.IsPublished && course.TeacherId != request.RequesterTeacherId && !request.IsPrivilegedStaff)
            throw new NotFoundException(nameof(Course), request.CourseId);

        return new CourseDetailsDto(
            course.Id, course.Title, course.Description, course.CoverImageUrl, course.Price,
            course.TeacherId, course.Teacher.User.FullName, course.SubjectId, course.Subject.Name, course.GradeId, course.Grade.Name,
            course.IsPublished,
            course.Reviews.Count == 0 ? 0 : Math.Round(course.Reviews.Average(r => (double)r.Rating), 1),
            course.Reviews.Count,
            course.Lessons.OrderBy(l => l.OrderIndex)
                .Select(l => new LessonDto(l.Id, l.Title, l.DurationSeconds, l.OrderIndex, l.IsFreePreview))
                .ToList());
    }
}
