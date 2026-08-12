using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Reviews.Queries.GetTeacherReviews;

public record GetTeacherReviewsQuery(int TeacherId, int Page = 1, int PageSize = 10) : IRequest<TeacherReviewsDto>;

public record TeacherReviewItemDto(
    int Id, int CourseId, string CourseTitle, string StudentName, string? StudentImageUrl,
    short Rating, string? Comment, DateTime CreatedAt);

public record TeacherReviewsDto(double AverageRating, int TotalCount, List<TeacherReviewItemDto> Items);

public class GetTeacherReviewsQueryHandler : IRequestHandler<GetTeacherReviewsQuery, TeacherReviewsDto>
{
    private readonly IApplicationDbContext _db;

    public GetTeacherReviewsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<TeacherReviewsDto> Handle(GetTeacherReviewsQuery request, CancellationToken cancellationToken)
    {
        var reviewsQuery = _db.Reviews.Where(r => r.TeacherId == request.TeacherId);

        var totalCount = await reviewsQuery.CountAsync(cancellationToken);
        var averageRating = totalCount == 0
            ? 0
            : await reviewsQuery.AverageAsync(r => (double)r.Rating, cancellationToken);

        var items = await reviewsQuery
            .OrderByDescending(r => r.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(r => new TeacherReviewItemDto(
                r.Id, r.CourseId, r.Course.Title, r.Student.User.FullName, r.Student.User.ProfileImageUrl,
                r.Rating, r.Comment, r.CreatedAt))
            .ToListAsync(cancellationToken);

        return new TeacherReviewsDto(Math.Round(averageRating, 1), totalCount, items);
    }
}
