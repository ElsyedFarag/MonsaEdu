using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Reviews.Queries.GetCourseReviews;

public record GetCourseReviewsQuery(int CourseId, int Page = 1, int PageSize = 10) : IRequest<CourseReviewsDto>;

public record ReviewItemDto(int Id, int StudentId, string StudentName, string? StudentImageUrl, short Rating, string? Comment, DateTime CreatedAt);

public record CourseReviewsDto(double AverageRating, int TotalCount, List<ReviewItemDto> Items);

public class GetCourseReviewsQueryHandler : IRequestHandler<GetCourseReviewsQuery, CourseReviewsDto>
{
    private readonly IApplicationDbContext _db;

    public GetCourseReviewsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CourseReviewsDto> Handle(GetCourseReviewsQuery request, CancellationToken cancellationToken)
    {
        var reviewsQuery = _db.Reviews.Where(r => r.CourseId == request.CourseId);

        var totalCount = await reviewsQuery.CountAsync(cancellationToken);
        var averageRating = totalCount == 0
            ? 0
            : await reviewsQuery.AverageAsync(r => (double)r.Rating, cancellationToken);

        var items = await reviewsQuery
            .OrderByDescending(r => r.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(r => new ReviewItemDto(
                r.Id, r.StudentId, r.Student.User.FullName, r.Student.User.ProfileImageUrl,
                r.Rating, r.Comment, r.CreatedAt))
            .ToListAsync(cancellationToken);

        return new CourseReviewsDto(Math.Round(averageRating, 1), totalCount, items);
    }
}
