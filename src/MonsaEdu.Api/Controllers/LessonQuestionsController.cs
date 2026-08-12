using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.LessonQuestions.Commands.AskLessonQuestion;
using MonsaEdu.Application.Features.LessonQuestions.Commands.DeleteLessonQuestion;
using MonsaEdu.Application.Features.LessonQuestions.Commands.DeleteLessonQuestionReply;
using MonsaEdu.Application.Features.LessonQuestions.Commands.ReplyToLessonQuestion;
using MonsaEdu.Application.Features.LessonQuestions.Commands.ResolveLessonQuestion;
using MonsaEdu.Application.Features.LessonQuestions.Commands.ToggleQuestionUpvote;
using MonsaEdu.Application.Features.LessonQuestions.Commands.ToggleReplyUpvote;
using MonsaEdu.Application.Features.LessonQuestions.Queries.GetLessonQuestions;

namespace MonsaEdu.Api.Controllers;

// قسم أسئلة وأجوبة تحت كل درس - راجع MonsaEdu.Application/Features/LessonQuestions للمنطق الكامل.
// نفس قاعدة وصول مشاهدة الدرس (GetLessonForWatchQuery): طالب عنده اشتراك فعّال أو الدرس معاينة
// مجانية، أو المدرّس المالك، أو الأدمن/السوبر أدمن.
// نقاش المادة العام (مش مربوط بدرس) موجود في CourseQuestionsController، وبيشارك نفس مسارات
// الرد/الحذف/التصويت هنا لأنها شغالة بمعرف السؤال/الرد بغض النظر عن نطاقه
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LessonQuestionsController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public LessonQuestionsController(ISender mediator, ICurrentUserProfileService profile)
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

    [HttpGet("lesson/{lessonId:int}")]
    public async Task<ActionResult<LessonQuestionsResultDto>> GetByLesson(
        int lessonId, [FromQuery] LessonQuestionSortBy sortBy = LessonQuestionSortBy.Newest,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var (studentId, teacherId) = await ResolveViewerAsync();
        var userId = _profile.RequireUserId();
        var query = new GetLessonQuestionsQuery(lessonId, studentId, teacherId, IsPrivilegedStaff, userId, sortBy, page, pageSize);
        return Ok(await _mediator.Send(query));
    }

    public record AskLessonQuestionRequest(string Body);

    [HttpPost("lesson/{lessonId:int}")]
    public async Task<ActionResult<int>> Ask(int lessonId, AskLessonQuestionRequest request)
    {
        var (studentId, teacherId) = await ResolveViewerAsync();
        var userId = _profile.RequireUserId();
        var command = new AskLessonQuestionCommand(lessonId, userId, studentId, teacherId, IsPrivilegedStaff, request.Body);
        return Ok(await _mediator.Send(command));
    }

    public record ReplyToLessonQuestionRequest(string Body);

    [HttpPost("{questionId:int}/replies")]
    public async Task<ActionResult<int>> Reply(int questionId, ReplyToLessonQuestionRequest request)
    {
        var (studentId, teacherId) = await ResolveViewerAsync();
        var userId = _profile.RequireUserId();
        var command = new ReplyToLessonQuestionCommand(questionId, userId, studentId, teacherId, IsPrivilegedStaff, request.Body);
        return Ok(await _mediator.Send(command));
    }

    public record ResolveLessonQuestionRequest(bool IsResolved);

    // المدرّس المالك (أو الإدارة) بس يقدر يعلّم السؤال كـ"محلول"/"غير محلول"
    [HttpPut("{questionId:int}/resolve")]
    public async Task<IActionResult> Resolve(int questionId, ResolveLessonQuestionRequest request)
    {
        var (_, teacherId) = await ResolveViewerAsync();
        await _mediator.Send(new ResolveLessonQuestionCommand(questionId, teacherId, IsPrivilegedStaff, request.IsResolved));
        return NoContent();
    }

    [HttpDelete("{questionId:int}")]
    public async Task<IActionResult> DeleteQuestion(int questionId)
    {
        var (_, teacherId) = await ResolveViewerAsync();
        var userId = _profile.RequireUserId();
        await _mediator.Send(new DeleteLessonQuestionCommand(questionId, userId, teacherId, IsPrivilegedStaff));
        return NoContent();
    }

    [HttpDelete("replies/{replyId:int}")]
    public async Task<IActionResult> DeleteReply(int replyId)
    {
        var (_, teacherId) = await ResolveViewerAsync();
        var userId = _profile.RequireUserId();
        await _mediator.Send(new DeleteLessonQuestionReplyCommand(replyId, userId, teacherId, IsPrivilegedStaff));
        return NoContent();
    }

    // تبديل تصويت "مفيد" على سؤال - نداء تاني بنفس الـ Id بيشيل التصويت
    [HttpPost("{questionId:int}/upvote")]
    public async Task<ActionResult<ToggleUpvoteResultDto>> ToggleQuestionUpvote(int questionId)
    {
        var (studentId, teacherId) = await ResolveViewerAsync();
        var userId = _profile.RequireUserId();
        var command = new ToggleQuestionUpvoteCommand(questionId, userId, studentId, teacherId, IsPrivilegedStaff);
        return Ok(await _mediator.Send(command));
    }

    [HttpPost("replies/{replyId:int}/upvote")]
    public async Task<ActionResult<ToggleUpvoteResultDto>> ToggleReplyUpvote(int replyId)
    {
        var (studentId, teacherId) = await ResolveViewerAsync();
        var userId = _profile.RequireUserId();
        var command = new ToggleReplyUpvoteCommand(replyId, userId, studentId, teacherId, IsPrivilegedStaff);
        return Ok(await _mediator.Send(command));
    }
}
