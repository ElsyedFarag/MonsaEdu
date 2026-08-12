using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Gamification.Queries.GetAllBadges;
using MonsaEdu.Application.Features.Gamification.Queries.GetLeaderboard;
using MonsaEdu.Application.Features.Gamification.Queries.GetMyGamificationSummary;
using MonsaEdu.Application.Features.Gamification.Queries.GetMyPointsHistory;

namespace MonsaEdu.Api.Controllers;

// نظام التحفيز (Gamification): نقاط، شارات إنجاز، لوحة صدارة - راجع GamificationService
// (Application/Common/Services) لمنطق منح النقاط تلقائيًا عند إكمال درس/النجاح في امتحان/
// تسليم واجب/الحضور/إصدار شهادة
[ApiController]
[Route("api/[controller]")]
public class GamificationController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public GamificationController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    // ملخص نقاط وشارات الطالب الحالي (إجمالي النقاط، ترتيبه بمرحلته، الشارات المحصّلة والمقفولة)
    [HttpGet("me")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<MyGamificationSummaryDto>> Me()
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new GetMyGamificationSummaryQuery(studentId)));
    }

    // سجل نقاطي بشكل تاريخي (Pagination)
    [HttpGet("points-history")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<PointsHistoryDto>> PointsHistory([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new GetMyPointsHistoryQuery(studentId, page, pageSize)));
    }

    // لوحة الصدارة - افتراضيًا مفلترة بمرحلة الطالب الحالي (byGrade=false لعرض لوحة عامة
    // على مستوى المنصة كلها بدل ما تتقيد بالمرحلة الدراسية)
    [HttpGet("leaderboard")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<LeaderboardDto>> Leaderboard([FromQuery] bool byGrade = true, [FromQuery] int top = 50)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new GetLeaderboardQuery(studentId, byGrade, top)));
    }

    // كتالوج كل الشارات المتاحة على المنصة - عام، مفيد لتحفيز أي زائر يشوف إيه اللي ممكن يحققه
    [HttpGet("badges")]
    [AllowAnonymous]
    public async Task<ActionResult<List<BadgeDto>>> Badges()
        => Ok(await _mediator.Send(new GetAllBadgesQuery()));
}
