using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Constants;
using MonsaEdu.Application.Features.Courses.Commands.CreateCourse;
using MonsaEdu.Application.Features.Courses.Commands.DeleteCourse;
using MonsaEdu.Application.Features.Courses.Commands.UpdateCourse;
using MonsaEdu.Application.Features.Courses.Queries.GetCourseById;
using MonsaEdu.Application.Features.Courses.Queries.GetCourses;
using MonsaEdu.Application.Features.Courses.Queries.GetFeaturedCourses;
using MonsaEdu.Application.Features.Courses.Queries.GetMySubscriptions;
using MonsaEdu.Application.Features.Courses.Queries.GetSuggestedCourses;
using MonsaEdu.Application.Features.Courses.Queries.GetTeacherActionItems;
using MonsaEdu.Application.Features.Courses.Queries.GetTeacherCourses;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CoursesController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public CoursesController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<CourseListItemDto>>> GetCourses([FromQuery] GetCoursesQuery query)
        => Ok(await _mediator.Send(query));

    // "المواد الأكثر طلبًا" - مرتبة بعدد الاشتراكات الكلي، تُستخدم في قسم "مواد مميزة"
    // بالصفحة الرئيسية. Route حرفي (مش {id:int}) فمفيش تعارض مع GetById تحت.
    [HttpGet("featured")]
    [AllowAnonymous]
    public async Task<ActionResult<List<FeaturedCourseDto>>> GetFeatured([FromQuery] int count = 6)
        => Ok(await _mediator.Send(new GetFeaturedCoursesQuery(count)));

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<CourseDetailsDto>> GetById(int id)
    {
        // لازم نحدد هوية المدرس/الإدارة صراحةً (لو المستخدم مسجّل دخول) عشان دورة غير منشورة
        // تفضل مخفية عن أي زائر تاني - راجع GetCourseByIdQueryHandler لتفاصيل الفحص.
        int? teacherId = null;
        var isPrivilegedStaff = false;
        if (User.Identity?.IsAuthenticated == true)
        {
            if (User.IsInRole("Teacher")) teacherId = await _profile.RequireTeacherIdAsync();
            else if (User.IsInRole("Admin") || User.IsInRole("SuperAdmin")) isPrivilegedStaff = true;
        }

        return Ok(await _mediator.Send(new GetCourseByIdQuery(id, teacherId, isPrivilegedStaff)));
    }

    [HttpGet("mine")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<List<MySubscriptionDto>>> GetMine()
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new GetMySubscriptionsQuery(studentId)));
    }

    // "مواد مقترحة" بناءً على تاريخ اشتراكات الطالب - راجع GetSuggestedCoursesQueryHandler للمنطق
    [HttpGet("suggested")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<List<SuggestedCourseDto>>> GetSuggested([FromQuery] int count = 10)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new GetSuggestedCoursesQuery(studentId, count)));
    }

    [HttpGet("teacher-mine")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<List<TeacherCourseDto>>> GetTeacherMine()
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new GetTeacherCoursesQuery(teacherId)));
    }

    // ملخّص "محتاج فعل مني دلوقتي" لكارت Action Items في داشبورد المدرّس - راجع
    // GetTeacherActionItemsQueryHandler لتفاصيل كل نوع
    [HttpGet("teacher-mine/action-items")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<TeacherActionItemsDto>> GetTeacherActionItems()
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new GetTeacherActionItemsQuery(teacherId)));
    }

    // البيانات دي بتيجي من الطلب، لكن هوية المدرس نفسه بتتحدد من الـ JWT مش من العميل
    public record CreateCourseRequest(int SubjectId, int GradeId, string Title, string? Description, string? CoverImageUrl, decimal Price, string? Semester);

    [HttpPost]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.CoursesCreate)]
    public async Task<ActionResult<int>> Create(CreateCourseRequest request)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        var command = new CreateCourseCommand(
            teacherId, request.SubjectId, request.GradeId, request.Title,
            request.Description, request.CoverImageUrl, request.Price, request.Semester);

        var id = await _mediator.Send(command);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    public record UpdateCourseRequest(int SubjectId, int GradeId, string Title, string? Description, string? CoverImageUrl, decimal Price, string? Semester);

    [HttpPut("{id:int}")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.CoursesManageOwn)]
    public async Task<IActionResult> Update(int id, UpdateCourseRequest request)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        await _mediator.Send(new UpdateCourseCommand(
            id, teacherId, request.SubjectId, request.GradeId, request.Title,
            request.Description, request.CoverImageUrl, request.Price, request.Semester));
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.CoursesManageOwn)]
    public async Task<IActionResult> Delete(int id)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        await _mediator.Send(new DeleteCourseCommand(id, teacherId));
        return NoContent();
    }
}
