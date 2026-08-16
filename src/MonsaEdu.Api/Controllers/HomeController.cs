using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Features.Home.Queries.GetFeaturedReviews;
using MonsaEdu.Application.Features.Home.Queries.GetFeaturedTeachers;
using MonsaEdu.Application.Features.Home.Queries.GetPlatformStats;
using MonsaEdu.Application.Features.Home.Queries.GetTeacherProfile;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class HomeController : ControllerBase
{
    private readonly ISender _mediator;

    public HomeController(ISender mediator) => _mediator = mediator;

    [HttpGet("featured-teachers")]
    public async Task<ActionResult<List<FeaturedTeacherDto>>> FeaturedTeachers()
        => Ok(await _mediator.Send(new GetFeaturedTeachersQuery()));

    [HttpGet("featured-reviews")]
    public async Task<ActionResult<List<FeaturedReviewDto>>> FeaturedReviews()
        => Ok(await _mediator.Send(new GetFeaturedReviewsQuery()));

    // شريط الثقة بالصفحة الرئيسية (عدد الطلاب/المدرسين/المواد) - أرقام حقيقية من قاعدة البيانات
    [HttpGet("platform-stats")]
    public async Task<ActionResult<PlatformStatsDto>> PlatformStats()
        => Ok(await _mediator.Send(new GetPlatformStatsQuery()));

    [HttpGet("teachers/{teacherId:int}")]
    public async Task<ActionResult<TeacherProfileDto>> TeacherProfile(int teacherId)
        => Ok(await _mediator.Send(new GetTeacherProfileQuery(teacherId)));
}
