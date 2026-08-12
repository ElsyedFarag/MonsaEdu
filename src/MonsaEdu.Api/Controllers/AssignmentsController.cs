using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Constants;
using MonsaEdu.Application.Features.Assignments.Commands.CreateAssignment;
using MonsaEdu.Application.Features.Assignments.Commands.GradeAssignment;
using MonsaEdu.Application.Features.Assignments.Commands.SubmitAssignment;
using MonsaEdu.Application.Features.Assignments.Commands.SuggestAssignmentGrade;
using MonsaEdu.Application.Features.Assignments.Queries.GetAssignmentPlagiarismReport;
using MonsaEdu.Application.Features.Assignments.Queries.GetAssignmentSubmissions;
using MonsaEdu.Application.Features.Assignments.Queries.GetCourseAssignments;
using MonsaEdu.Application.Features.Assignments.Queries.GetStudentSubmission;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AssignmentsController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public AssignmentsController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    public record CreateAssignmentRequest(int CourseId, string Title, string? Description, DateTime DueDate, decimal? MaxMarks);

    [HttpPost]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.AssignmentsManageOwn)]
    public async Task<ActionResult<int>> Create(CreateAssignmentRequest request)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        var command = new CreateAssignmentCommand(request.CourseId, teacherId, request.Title, request.Description, request.DueDate, request.MaxMarks);
        return Ok(await _mediator.Send(command));
    }

    [HttpGet("course/{courseId:int}")]
    [Authorize]
    public async Task<ActionResult<List<AssignmentListItemDto>>> GetByCourse(int courseId)
        => Ok(await _mediator.Send(new GetCourseAssignmentsQuery(courseId)));

    public record SubmitAssignmentRequest(int AssignmentId, string? FileUrl, string? AnswerText);

    [HttpPost("submit")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<int>> Submit(SubmitAssignmentRequest request)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        var command = new SubmitAssignmentCommand(request.AssignmentId, studentId, request.FileUrl, request.AnswerText);
        return Ok(await _mediator.Send(command));
    }

    [HttpGet("{assignmentId:int}/submissions")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.AssignmentsManageOwn)]
    public async Task<ActionResult<List<SubmissionListItemDto>>> GetSubmissions(int assignmentId)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new GetAssignmentSubmissionsQuery(assignmentId, teacherId)));
    }

    [HttpGet("{assignmentId:int}/my-submission")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<StudentSubmissionDto?>> GetMySubmission(int assignmentId)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new GetStudentSubmissionQuery(assignmentId, studentId)));
    }

    // كشف التشابه/الغش بين تسليمات الواجب - threshold اختياري (0-1) لو المدرس عايز يشدّد
    // أو يخفّف العتبة الافتراضية (راجع GetAssignmentPlagiarismReportQueryHandler)
    [HttpGet("{assignmentId:int}/plagiarism-report")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.AssignmentsManageOwn)]
    public async Task<ActionResult<AssignmentPlagiarismReportDto>> GetPlagiarismReport(int assignmentId, [FromQuery] double? threshold = null)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new GetAssignmentPlagiarismReportQuery(assignmentId, teacherId, threshold)));
    }

    public record GradeAssignmentBody(decimal Marks, string? TeacherFeedback);

    [HttpPut("submissions/{submissionId:int}/grade")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.AssignmentsManageOwn)]
    public async Task<IActionResult> Grade(int submissionId, GradeAssignmentBody body)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        await _mediator.Send(new GradeAssignmentCommand(submissionId, teacherId, body.Marks, body.TeacherFeedback));
        return NoContent();
    }

    // اقتراح تصحيح أولي بالذكاء الاصطناعي - اقتراح بس، المدرس بيراجعه ويأكّده (أو يعدّله)
    // بعدين عن طريق نفس إندبوينت الدرجة العادي فوق (submissions/{id}/grade)
    public record SuggestGradeBody(string? ModelAnswerOrRubric);

    [HttpPost("submissions/{submissionId:int}/suggest-grade")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.AssignmentsManageOwn)]
    public async Task<ActionResult<SuggestAssignmentGradeResult>> SuggestGrade(int submissionId, SuggestGradeBody body)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new SuggestAssignmentGradeCommand(submissionId, teacherId, body.ModelAnswerOrRubric)));
    }
}
