using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.LessonQuestions.Common;

namespace MonsaEdu.Application.Features.LessonQuestions.Queries.GetLessonQuestions;

public enum LessonQuestionSortBy
{
    Newest = 0,
    MostUpvoted = 1,
    // الأسئلة غير المجاوبة الأول (مرتبة بالأحدث داخل كل مجموعة)، وبعدها المجاوبة
    UnresolvedFirst = 2,
}

// CurrentUserId اختياري (زائر مش مسجّل دخول) - بيستخدم بس عشان نحدد IsUpvotedByMe لكل سؤال/رد
public record GetLessonQuestionsQuery(
    int LessonId, int? StudentId, int? TeacherId, bool IsPrivilegedStaff, int? CurrentUserId,
    LessonQuestionSortBy SortBy = LessonQuestionSortBy.Newest, int Page = 1, int PageSize = 10)
    : IRequest<LessonQuestionsResultDto>;

public record LessonQuestionReplyDto(
    int Id, int UserId, string UserFullName, string? UserImageUrl, bool IsFromTeacher, string Body,
    DateTime CreatedAt, int UpvotesCount, bool IsUpvotedByMe);

public record LessonQuestionDto(
    int Id, int UserId, string UserFullName, string? UserImageUrl, string Body, bool IsResolved,
    DateTime CreatedAt, int UpvotesCount, bool IsUpvotedByMe, List<LessonQuestionReplyDto> Replies);

public record LessonQuestionsResultDto(int TotalCount, List<LessonQuestionDto> Items);

public class GetLessonQuestionsQueryHandler : IRequestHandler<GetLessonQuestionsQuery, LessonQuestionsResultDto>
{
    private readonly IApplicationDbContext _db;

    public GetLessonQuestionsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<LessonQuestionsResultDto> Handle(GetLessonQuestionsQuery request, CancellationToken cancellationToken)
    {
        await LessonQuestionAccess.RequireLessonAccessAsync(
            _db, request.LessonId, request.StudentId, request.TeacherId, request.IsPrivilegedStaff, cancellationToken);

        var baseQuery = _db.LessonQuestions.Where(q => q.LessonId == request.LessonId);

        return await LessonQuestionProjection.ToPagedResultAsync(
            _db, baseQuery, request.CurrentUserId, request.SortBy, request.Page, request.PageSize, cancellationToken);
    }
}
