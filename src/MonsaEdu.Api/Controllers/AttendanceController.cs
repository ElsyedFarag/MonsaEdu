using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Attendance.Commands.MarkAttendance;
using MonsaEdu.Application.Features.Attendance.Queries.GetLiveSessionRoster;
using MonsaEdu.Application.Features.Attendance.Queries.GetStudentAttendance;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AttendanceController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public AttendanceController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    [HttpGet("live-session/{liveSessionId:int}/roster")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<List<RosterEntryDto>>> Roster(int liveSessionId)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new GetLiveSessionRosterQuery(liveSessionId, teacherId)));
    }

    public record MarkAttendanceRequest(List<AttendanceEntry> Entries);

    [HttpPost("live-session/{liveSessionId:int}")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<IActionResult> Mark(int liveSessionId, MarkAttendanceRequest request)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        await _mediator.Send(new MarkAttendanceCommand(liveSessionId, teacherId, request.Entries));
        return NoContent();
    }

    [HttpGet("mine")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<List<AttendanceRecordDto>>> Mine()
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new GetStudentAttendanceQuery(studentId)));
    }

    [HttpGet("student/{studentId:int}")]
    [Authorize(Policy = "ParentOnly")]
    public async Task<ActionResult<List<AttendanceRecordDto>>> ForChild(int studentId)
    {
        var parentId = await _profile.RequireParentIdAsync();
        return Ok(await _mediator.Send(new GetChildAttendanceQuery(parentId, studentId)));
    }
}
