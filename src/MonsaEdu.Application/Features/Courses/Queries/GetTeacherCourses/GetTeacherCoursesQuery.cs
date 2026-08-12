using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Courses.Queries.GetTeacherCourses;

// مواد المدرس كلها (منشورة وغير منشورة) - على عكس /courses العام اللي بيرجّع المنشور بس
public record GetTeacherCoursesQuery(int TeacherId) : IRequest<List<TeacherCourseDto>>;

public record TeacherCourseDto(
    int Id, string Title, decimal Price, string? CoverImageUrl, string SubjectName, string GradeName,
    bool IsPublished, int LessonsCount);

public class GetTeacherCoursesQueryHandler : IRequestHandler<GetTeacherCoursesQuery, List<TeacherCourseDto>>
{
    private readonly IApplicationDbContext _db;

    public GetTeacherCoursesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<TeacherCourseDto>> Handle(GetTeacherCoursesQuery request, CancellationToken cancellationToken)
    {
        return await _db.Courses
            .Include(c => c.Subject)
            .Include(c => c.Grade)
            .Where(c => c.TeacherId == request.TeacherId)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new TeacherCourseDto(
                c.Id, c.Title, c.Price, c.CoverImageUrl, c.Subject.Name, c.Grade.Name,
                c.IsPublished, c.Lessons.Count))
            .ToListAsync(cancellationToken);
    }
}
