using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Constants;
using MonsaEdu.Application.Features.LiveSessions.Commands.CreateLiveSession;
using MonsaEdu.Application.Features.LiveSessions.Commands.EndLiveSession;
using MonsaEdu.Application.Features.LiveSessions.Commands.JoinLiveSession;
using MonsaEdu.Application.Features.LiveSessions.Commands.LeaveLiveSession;
using MonsaEdu.Application.Features.LiveSessions.Commands.StartLiveSession;
using MonsaEdu.Application.Features.LiveSessions.Queries.GetCourseLiveSessions;
using MonsaEdu.Application.Features.LiveSessions.Queries.GetLiveSessionAttendance;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LiveSessionsController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public LiveSessionsController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    public record CreateLiveSessionRequest(int CourseId, string Title, string Provider, string? MeetingUrl, DateTime ScheduledAt, int? DurationMinutes);

    [HttpPost]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.LiveSessionsManageOwn)]
    public async Task<ActionResult<int>> Create(CreateLiveSessionRequest request)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        var command = new CreateLiveSessionCommand(request.CourseId, teacherId, request.Title, request.Provider, request.MeetingUrl, request.ScheduledAt, request.DurationMinutes);
        return Ok(await _mediator.Send(command));
    }

    [HttpGet("course/{courseId:int}")]
    [Authorize]
    public async Task<ActionResult<List<LiveSessionListItemDto>>> GetByCourse(int courseId)
        => Ok(await _mediator.Send(new GetCourseLiveSessionsQuery(courseId)));

    [HttpPost("{id:int}/start")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.LiveSessionsManageOwn)]
    public async Task<IActionResult> Start(int id)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        await _mediator.Send(new StartLiveSessionCommand(id, teacherId));
        return NoContent();
    }

    [HttpPost("{id:int}/join")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<JoinLiveSessionResult>> Join(int id)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new JoinLiveSessionCommand(id, studentId)));
    }

    [HttpPost("{id:int}/leave")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<IActionResult> Leave(int id)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        await _mediator.Send(new LeaveLiveSessionCommand(id, studentId));
        return NoContent();
    }

    [HttpPost("{id:int}/end")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.LiveSessionsManageOwn)]
    public async Task<IActionResult> End(int id, [FromQuery] string? recordingUrl)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        await _mediator.Send(new EndLiveSessionCommand(id, teacherId, recordingUrl));
        return NoContent();
    }

    [HttpGet("{id:int}/attendance")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.LiveSessionsManageOwn)]
    public async Task<ActionResult<List<AttendanceItemDto>>> GetAttendance(int id)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new GetLiveSessionAttendanceQuery(id, teacherId)));
    }
}
