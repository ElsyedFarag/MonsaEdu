using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.LessonQuestions.Queries.GetLessonQuestions;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.LessonQuestions.Common;

// منطق مشترك بين نقاش الدرس (GetLessonQuestionsQuery) ونقاش المادة العام (GetCourseQuestionsQuery)-
// نفس الترقيم (Pagination) والترتيب والـ DTO، الفرق الوحيد هو فلترة LessonId/CourseId قبل ما توصل هنا
public static class LessonQuestionProjection
{
    public static async Task<LessonQuestionsResultDto> ToPagedResultAsync(
        IApplicationDbContext db, IQueryable<LessonQuestion> baseQuery, int? currentUserId,
        LessonQuestionSortBy sortBy, int page, int pageSize, CancellationToken cancellationToken)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 50 ? 10 : pageSize;

        var totalCount = await baseQuery.CountAsync(cancellationToken);

        IQueryable<LessonQuestion> sorted = sortBy switch
        {
            LessonQuestionSortBy.MostUpvoted => baseQuery
                .OrderByDescending(q => q.Upvotes.Count)
                .ThenByDescending(q => q.CreatedAt),
            LessonQuestionSortBy.UnresolvedFirst => baseQuery
                .OrderBy(q => q.IsResolved)
                .ThenByDescending(q => q.CreatedAt),
            _ => baseQuery.OrderByDescending(q => q.CreatedAt),
        };

        var questions = await sorted
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(q => q.User)
            .Include(q => q.Upvotes)
            .Include(q => q.Replies.OrderBy(r => r.CreatedAt)).ThenInclude(r => r.User)
            .Include(q => q.Replies).ThenInclude(r => r.Upvotes)
            .ToListAsync(cancellationToken);

        var items = questions.Select(q => new LessonQuestionDto(
            q.Id, q.UserId, q.User.FullName, q.User.ProfileImageUrl, q.Body, q.IsResolved, q.CreatedAt,
            q.Upvotes.Count, currentUserId is not null && q.Upvotes.Any(v => v.UserId == currentUserId),
            q.Replies.Select(r => new LessonQuestionReplyDto(
                r.Id, r.UserId, r.User.FullName, r.User.ProfileImageUrl, r.IsFromTeacher, r.Body, r.CreatedAt,
                r.Upvotes.Count, currentUserId is not null && r.Upvotes.Any(v => v.UserId == currentUserId))
            ).ToList())
        ).ToList();

        return new LessonQuestionsResultDto(totalCount, items);
    }
}
