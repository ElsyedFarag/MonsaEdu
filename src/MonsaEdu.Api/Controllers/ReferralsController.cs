using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Referrals.Queries.GetMyReferralOverview;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/referrals")]
[Authorize(Policy = "StudentOnly")]
public class ReferralsController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public ReferralsController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    // كود الإحالة بتاع الطالب الحالي، رصيد محفظته، وقائمة كل اللي دعاهم للمنصة وحالتهم
    [HttpGet("mine")]
    public async Task<ActionResult<MyReferralOverviewDto>> GetMine()
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new GetMyReferralOverviewQuery(studentId)));
    }
}
