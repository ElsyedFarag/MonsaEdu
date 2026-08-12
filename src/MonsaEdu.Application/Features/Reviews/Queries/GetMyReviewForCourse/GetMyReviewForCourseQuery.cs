using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Reviews.Queries.GetMyReviewForCourse;

public record GetMyReviewForCourseQuery(int StudentId, int CourseId) : IRequest<MyReviewDto?>;

public record MyReviewDto(int Id, short Rating, string? Comment);

public class GetMyReviewForCourseQueryHandler : IRequestHandler<GetMyReviewForCourseQuery, MyReviewDto?>
{
    private readonly IApplicationDbContext _db;

    public GetMyReviewForCourseQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<MyReviewDto?> Handle(GetMyReviewForCourseQuery request, CancellationToken cancellationToken)
    {
        return await _db.Reviews
            .Where(r => r.StudentId == request.StudentId && r.CourseId == request.CourseId)
            .Select(r => new MyReviewDto(r.Id, r.Rating, r.Comment))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
