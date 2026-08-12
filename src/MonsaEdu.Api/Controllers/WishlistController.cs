using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Courses.Queries.GetCourses;
using MonsaEdu.Application.Features.Wishlist.Commands.AddToWishlist;
using MonsaEdu.Application.Features.Wishlist.Commands.RemoveFromWishlist;
using MonsaEdu.Application.Features.Wishlist.Queries.GetMyWishlist;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/wishlist")]
[Authorize(Policy = "StudentOnly")]
public class WishlistController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public WishlistController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    [HttpGet]
    public async Task<ActionResult<List<CourseListItemDto>>> GetMyWishlist()
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new GetMyWishlistQuery(studentId)));
    }

    // خفيفة (معرّفات بس، من غير تفاصيل) - بتتنادى غالبًا في أي صفحة فيها كروت مواد عشان نلوّن أيقونة "❤" صح
    [HttpGet("ids")]
    public async Task<ActionResult<List<int>>> GetMyWishlistIds()
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new GetMyWishlistIdsQuery(studentId)));
    }

    [HttpPost("{courseId:int}")]
    public async Task<IActionResult> Add(int courseId)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        await _mediator.Send(new AddToWishlistCommand(studentId, courseId));
        return NoContent();
    }

    [HttpDelete("{courseId:int}")]
    public async Task<IActionResult> Remove(int courseId)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        await _mediator.Send(new RemoveFromWishlistCommand(studentId, courseId));
        return NoContent();
    }
}
