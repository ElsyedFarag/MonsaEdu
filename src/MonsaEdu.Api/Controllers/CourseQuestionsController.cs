using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.LessonQuestions.Commands.AskCourseQuestion;
using MonsaEdu.Application.Features.LessonQuestions.Queries.GetCourseQuestions;
using MonsaEdu.Application.Features.LessonQuestions.Queries.GetLessonQuestions;

namespace MonsaEdu.Api.Controllers;

// نقاش عام على مستوى المادة كلها (مش مربوط بدرس معيّن) - "استفسارات عامة عن المادة".
// الرد/الحذف/التصويت على أسئلة النقاش ده موجودين في LessonQuestionsController لأنهم شغالين
// بمعرف السؤال/الرد نفسه بغض النظر عن كونه سؤال درس أو سؤال مادة عام
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CourseQuestionsController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public CourseQuestionsController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    private bool IsPrivilegedStaff => User.IsInRole("SuperAdmin") || User.IsInRole("Admin");

    private async Task<(int? studentId, int? teacherId)> ResolveViewerAsync()
    {
        int? studentId = User.IsInRole("Student") ? await _profile.RequireStudentIdAsync() : null;
        int? teacherId = User.IsInRole("Teacher") ? await _profile.RequireTeacherIdAsync() : null;
        return (studentId, teacherId);
    }

    [HttpGet("course/{courseId:int}")]
    public async Task<ActionResult<LessonQuestionsResultDto>> GetByCourse(
        int courseId, [FromQuery] LessonQuestionSortBy sortBy = LessonQuestionSortBy.Newest,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var (studentId, teacherId) = await ResolveViewerAsync();
        var userId = _profile.RequireUserId();
        var query = new GetCourseQuestionsQuery(courseId, studentId, teacherId, IsPrivilegedStaff, userId, sortBy, page, pageSize);
        return Ok(await _mediator.Send(query));
    }

    public record AskCourseQuestionRequest(string Body);

    [HttpPost("course/{courseId:int}")]
    public async Task<ActionResult<int>> Ask(int courseId, AskCourseQuestionRequest request)
    {
        var (studentId, teacherId) = await ResolveViewerAsync();
        var userId = _profile.RequireUserId();
        var command = new AskCourseQuestionCommand(courseId, userId, studentId, teacherId, IsPrivilegedStaff, request.Body);
        return Ok(await _mediator.Send(command));
    }
}
