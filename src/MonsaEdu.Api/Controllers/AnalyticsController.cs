using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Analytics.Queries.GetCourseAnalytics;
using MonsaEdu.Application.Features.Analytics.Queries.GetStudentLearningAnalytics;

namespace MonsaEdu.Api.Controllers;

// تحليلات تقدّم حقيقية (Learning Analytics): رسم بياني لتقدّم الطالب عبر الوقت، ونقاط ضعفه
// حسب المادة - مش مجرد الدرجة النهائية لكل امتحان لوحده
[ApiController]
[Route("api/[controller]")]
public class AnalyticsController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public AnalyticsController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    // ===== الطالب - تحليلاته الشخصية =====

    [HttpGet("my-progress")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<LearningAnalyticsDto>> MyProgress()
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new GetStudentLearningAnalyticsQuery(studentId)));
    }

    // ===== ولي الأمر - تحليلات ابنه/ابنته =====

    [HttpGet("students/{studentId:int}")]
    [Authorize(Policy = "ParentOnly")]
    public async Task<ActionResult<LearningAnalyticsDto>> ForChild(int studentId)
    {
        var parentId = await _profile.RequireParentIdAsync();
        return Ok(await _mediator.Send(new GetChildLearningAnalyticsQuery(parentId, studentId)));
    }

    // ===== المدرس - تحليلات مادته =====

    [HttpGet("courses/{courseId:int}")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<CourseAnalyticsDto>> ForCourse(int courseId)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new GetCourseAnalyticsQuery(courseId, teacherId)));
    }

    [HttpGet("courses/{courseId:int}/students/{studentId:int}")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<LearningAnalyticsDto>> ForCourseStudent(int courseId, int studentId)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new GetCourseStudentAnalyticsQuery(courseId, teacherId, studentId)));
    }
}
