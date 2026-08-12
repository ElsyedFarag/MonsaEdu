using MediatR;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.LessonQuestions.Common;
using MonsaEdu.Application.Features.LessonQuestions.Queries.GetLessonQuestions;

namespace MonsaEdu.Application.Features.LessonQuestions.Queries.GetCourseQuestions;

// نقاش عام على مستوى المادة كلها (مش مربوط بدرس معيّن) - "استفسارات عامة عن المادة"،
// بيستخدم نفس جدول LessonQuestion بس بـ LessonId = null
public record GetCourseQuestionsQuery(
    int CourseId, int? StudentId, int? TeacherId, bool IsPrivilegedStaff, int? CurrentUserId,
    LessonQuestionSortBy SortBy = LessonQuestionSortBy.Newest, int Page = 1, int PageSize = 10)
    : IRequest<LessonQuestionsResultDto>;

public class GetCourseQuestionsQueryHandler : IRequestHandler<GetCourseQuestionsQuery, LessonQuestionsResultDto>
{
    private readonly IApplicationDbContext _db;

    public GetCourseQuestionsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<LessonQuestionsResultDto> Handle(GetCourseQuestionsQuery request, CancellationToken cancellationToken)
    {
        await LessonQuestionAccess.RequireCourseAccessAsync(
            _db, request.CourseId, request.StudentId, request.TeacherId, request.IsPrivilegedStaff, cancellationToken);

        var baseQuery = _db.LessonQuestions.Where(q => q.CourseId == request.CourseId && q.LessonId == null);

        return await LessonQuestionProjection.ToPagedResultAsync(
            _db, baseQuery, request.CurrentUserId, request.SortBy, request.Page, request.PageSize, cancellationToken);
    }
}
