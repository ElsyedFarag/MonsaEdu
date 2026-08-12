using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Reviews.Commands.CreateOrUpdateReview;
using MonsaEdu.Application.Features.Reviews.Commands.DeleteMyReview;
using MonsaEdu.Application.Features.Reviews.Commands.DeleteReview;
using MonsaEdu.Application.Features.Reviews.Queries.GetCourseReviews;
using MonsaEdu.Application.Features.Reviews.Queries.GetMyReviewForCourse;
using MonsaEdu.Application.Features.Reviews.Queries.GetTeacherReviews;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReviewsController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public ReviewsController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    // عامة (بدون تسجيل دخول) - بتتعرض في صفحة المادة العامة
    [HttpGet("course/{courseId:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<CourseReviewsDto>> GetCourseReviews(int courseId, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
        => Ok(await _mediator.Send(new GetCourseReviewsQuery(courseId, page, pageSize)));

    [HttpGet("teacher/{teacherId:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<TeacherReviewsDto>> GetTeacherReviews(int teacherId, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
        => Ok(await _mediator.Send(new GetTeacherReviewsQuery(teacherId, page, pageSize)));

    // نفس البيانات، بس للمدرس الحالي نفسه (بدون الحاجة إنه يعرف TeacherId بتاعه في الفرونت إند)
    [HttpGet("mine")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<TeacherReviewsDto>> GetMyReviewsAsTeacher([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new GetTeacherReviewsQuery(teacherId, page, pageSize)));
    }

    [HttpGet("course/{courseId:int}/mine")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<MyReviewDto?>> GetMyReview(int courseId)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new GetMyReviewForCourseQuery(studentId, courseId)));
    }

    [HttpPut("course/{courseId:int}")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<int>> CreateOrUpdateReview(int courseId, [FromBody] CreateOrUpdateReviewRequest request)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new CreateOrUpdateReviewCommand(studentId, courseId, request.Rating, request.Comment)));
    }

    // الطالب بيحذف تقييمه هو بس (مختلف عن الإندبوينت التاني اللي مخصص لإشراف الإدارة على أي تقييم)
    [HttpDelete("course/{courseId:int}/mine")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<IActionResult> DeleteMyReview(int courseId)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        await _mediator.Send(new DeleteMyReviewCommand(studentId, courseId));
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "AdminOrAbove")]
    public async Task<IActionResult> DeleteReview(int id)
    {
        await _mediator.Send(new DeleteReviewCommand(id));
        return NoContent();
    }
}

public record CreateOrUpdateReviewRequest(short Rating, string? Comment);
