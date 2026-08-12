using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Parents.Commands.RequestParentStudentLink;
using MonsaEdu.Application.Features.Parents.Queries.GetMyLinkedStudents;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "ParentOnly")]
public class ParentsController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public ParentsController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    public record RequestLinkRequest(string StudentPhone);

    [HttpPost("link-requests")]
    public async Task<ActionResult<int>> RequestLink(RequestLinkRequest request)
    {
        var parentId = await _profile.RequireParentIdAsync();
        return Ok(await _mediator.Send(new RequestParentStudentLinkCommand(parentId, request.StudentPhone)));
    }

    [HttpGet("my-students")]
    public async Task<ActionResult<List<LinkedStudentDto>>> GetMyStudents()
    {
        var parentId = await _profile.RequireParentIdAsync();
        return Ok(await _mediator.Send(new GetMyLinkedStudentsQuery(parentId)));
    }
}
