using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Home.Queries.GetTeacherProfile;

// بروفايل عام للمدرس (بيُعرض لأي زائر، حتى غير مسجّل دخول) - يظهر بياناته الأساسية
// ومتوسط تقييمه وعدد مواده المنشورة. مدرس غير معتمد (Not Approved) ميظهرش هنا خالص.
public record GetTeacherProfileQuery(int TeacherId) : IRequest<TeacherProfileDto>;

public record TeacherProfileDto(
    int TeacherId,
    string FullName,
    string? Bio,
    string? ProfileImageUrl,
    double AverageRating,
    int ReviewsCount,
    int CoursesCount
);

public class GetTeacherProfileQueryHandler : IRequestHandler<GetTeacherProfileQuery, TeacherProfileDto>
{
    private readonly IApplicationDbContext _db;

    public GetTeacherProfileQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<TeacherProfileDto> Handle(GetTeacherProfileQuery request, CancellationToken cancellationToken)
    {
        var teacher = await _db.Teachers
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Id == request.TeacherId && t.IsApproved, cancellationToken)
            ?? throw new NotFoundException(nameof(Teacher), request.TeacherId);

        var coursesCount = await _db.Courses.CountAsync(c => c.TeacherId == teacher.Id && c.IsPublished, cancellationToken);
        var reviewsQuery = _db.Reviews.Where(r => r.TeacherId == teacher.Id);
        var reviewsCount = await reviewsQuery.CountAsync(cancellationToken);
        var averageRating = reviewsCount == 0 ? 0 : await reviewsQuery.AverageAsync(r => (double)r.Rating, cancellationToken);

        return new TeacherProfileDto(
            teacher.Id, teacher.User.FullName, teacher.Bio, teacher.User.ProfileImageUrl,
            Math.Round(averageRating, 1), reviewsCount, coursesCount);
    }
}
