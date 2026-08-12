using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Constants;
using MonsaEdu.Application.Features.Lessons.Commands.AddLessonFile;
using MonsaEdu.Application.Features.Lessons.Commands.CreateLesson;
using MonsaEdu.Application.Features.Lessons.Commands.DeleteLesson;
using MonsaEdu.Application.Features.Lessons.Commands.DeleteLessonFile;
using MonsaEdu.Application.Features.Lessons.Commands.UpdateLesson;
using MonsaEdu.Application.Features.Lessons.Commands.UpdateLessonProgress;
using MonsaEdu.Application.Features.Lessons.Queries.GetCourseLessons;
using MonsaEdu.Application.Features.Lessons.Queries.GetCourseProgress;
using MonsaEdu.Application.Features.Lessons.Queries.GetLessonForEdit;
using MonsaEdu.Application.Features.Lessons.Queries.GetLessonForWatch;
using MonsaEdu.Application.Features.Lessons.Commands.SummarizeLesson;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LessonsController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public LessonsController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    public record CreateLessonRequest(int CourseId, string Title, string? VideoUrl, int? DurationSeconds, int OrderIndex, bool IsFreePreview);

    [HttpPost]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.LessonsManageOwn)]
    public async Task<ActionResult<int>> Create(CreateLessonRequest request)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        var command = new CreateLessonCommand(
            request.CourseId, teacherId, request.Title, request.VideoUrl,
            request.DurationSeconds, request.OrderIndex, request.IsFreePreview);
        return Ok(await _mediator.Send(command));
    }

    [HttpGet("{id:int}/edit")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.LessonsManageOwn)]
    public async Task<ActionResult<LessonEditDto>> GetForEdit(int id)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new GetLessonForEditQuery(id, teacherId)));
    }

    public record UpdateLessonRequest(string Title, string? VideoUrl, int? DurationSeconds, int OrderIndex, bool IsFreePreview);

    [HttpPut("{id:int}")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.LessonsManageOwn)]
    public async Task<IActionResult> Update(int id, UpdateLessonRequest request)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        await _mediator.Send(new UpdateLessonCommand(
            id, teacherId, request.Title, request.VideoUrl, request.DurationSeconds, request.OrderIndex, request.IsFreePreview));
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.LessonsManageOwn)]
    public async Task<IActionResult> Delete(int id)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        await _mediator.Send(new DeleteLessonCommand(id, teacherId));
        return NoContent();
    }

    // ===== مشاهدة الدروس (الطالب/المدرّس المالك/الأدمن) =====

    [HttpGet("course/{courseId:int}")]
    [Authorize]
    public async Task<ActionResult<List<CourseLessonDto>>> GetByCourse(int courseId)
    {
        int? studentId = User.IsInRole("Student") ? await _profile.RequireStudentIdAsync() : null;
        return Ok(await _mediator.Send(new GetCourseLessonsQuery(courseId, studentId)));
    }

    [HttpGet("{id:int}/watch")]
    [Authorize]
    public async Task<ActionResult<LessonWatchDto>> Watch(int id)
    {
        var isPrivilegedStaff = User.IsInRole("SuperAdmin") || User.IsInRole("Admin");
        int? studentId = User.IsInRole("Student") ? await _profile.RequireStudentIdAsync() : null;
        int? teacherId = User.IsInRole("Teacher") ? await _profile.RequireTeacherIdAsync() : null;
        return Ok(await _mediator.Send(new GetLessonForWatchQuery(id, studentId, teacherId, isPrivilegedStaff)));
    }

    // ===== تتبع تقدم الطالب =====

    public record UpdateLessonProgressRequest(int PositionSeconds, bool MarkCompleted);

    // بيتنادى بشكل دوري من مشغّل الفيديو بالفرونت اند وقت المشاهدة، وبردو لما الطالب يدوس
    // "تم إكمال الدرس" يدويًا (MarkCompleted=true)
    [HttpPut("{id:int}/progress")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<IActionResult> UpdateProgress(int id, UpdateLessonProgressRequest request)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        await _mediator.Send(new UpdateLessonProgressCommand(id, studentId, request.PositionSeconds, request.MarkCompleted));
        return NoContent();
    }

    // نسبة إتمام الطالب لكل دروس مادة معيّنة - لعرض شريط التقدم وعلامة "✓" جنب كل درس مكتمل
    [HttpGet("course/{courseId:int}/progress")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<CourseProgressDto>> GetCourseProgress(int courseId)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new GetCourseProgressQuery(courseId, studentId)));
    }

    // تلخيص الدرس بالذكاء الاصطناعي (بند 3.14 في وثيقة المتطلبات) - نفس شرط وصول المشاهدة بالظبط
    [HttpPost("{id:int}/summarize")]
    [Authorize]
    [EnableRateLimiting("AiGenerationPolicy")]
    public async Task<ActionResult<SummarizeLessonResult>> Summarize(int id)
    {
        var isPrivilegedStaff = User.IsInRole("SuperAdmin") || User.IsInRole("Admin");
        int? studentId = User.IsInRole("Student") ? await _profile.RequireStudentIdAsync() : null;
        int? teacherId = User.IsInRole("Teacher") ? await _profile.RequireTeacherIdAsync() : null;
        return Ok(await _mediator.Send(new SummarizeLessonCommand(id, studentId, teacherId, isPrivilegedStaff)));
    }

    // ===== مرفقات الدرس (المدرس) =====

    public record AddLessonFileRequest(string FileUrl, string? FileName, string? FileType);

    [HttpPost("{id:int}/files")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.LessonsManageOwn)]
    public async Task<ActionResult<int>> AddFile(int id, AddLessonFileRequest request)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new AddLessonFileCommand(id, teacherId, request.FileUrl, request.FileName, request.FileType)));
    }

    [HttpDelete("files/{fileId:int}")]
    [Authorize(Policy = "TeacherOnly")]
    [Authorize(Policy = PermissionCodes.LessonsManageOwn)]
    public async Task<IActionResult> DeleteFile(int fileId)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        await _mediator.Send(new DeleteLessonFileCommand(fileId, teacherId));
        return NoContent();
    }
}
