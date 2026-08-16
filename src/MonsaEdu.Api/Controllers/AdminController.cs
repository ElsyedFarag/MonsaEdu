using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Api.Common;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Constants;
using MonsaEdu.Application.Features.Admin.Commands.ApproveParentStudentLink;
using MonsaEdu.Application.Features.Admin.Commands.ApproveTeacher;
using MonsaEdu.Application.Features.Admin.Commands.CreateAd;
using MonsaEdu.Application.Features.Admin.Commands.CreateCenter;
using MonsaEdu.Application.Features.Admin.Commands.CreateGovernorate;
using MonsaEdu.Application.Features.Admin.Commands.CreateSubject;
using MonsaEdu.Application.Features.Admin.Commands.DeleteAd;
using MonsaEdu.Application.Features.Admin.Commands.DeleteCenter;
using MonsaEdu.Application.Features.Admin.Commands.DeleteGovernorate;
using MonsaEdu.Application.Features.Admin.Commands.DeleteSubject;
using MonsaEdu.Application.Features.Admin.Commands.PublishCourse;
using MonsaEdu.Application.Features.Admin.Commands.ToggleUserActive;
using MonsaEdu.Application.Features.Admin.Commands.UpdateAd;
using MonsaEdu.Application.Features.Admin.Commands.UpdateCenter;
using MonsaEdu.Application.Features.Admin.Commands.UpdateGovernorate;
using MonsaEdu.Application.Features.Admin.Commands.UpdateSubject;
using MonsaEdu.Application.Features.Admin.Commands.UpsertPaymentMethodSetting;
using MonsaEdu.Application.Features.Admin.Commands.UpdatePlatformSettings;
using MonsaEdu.Application.Features.Admin.Queries.GetAds;
using MonsaEdu.Application.Features.Admin.Queries.GetAuditLogs;
using MonsaEdu.Application.Features.Admin.Queries.GetAiUsageSummary;
using MonsaEdu.Application.Features.Admin.Queries.GetCoursesForReview;
using MonsaEdu.Application.Features.Admin.Queries.GetDashboardStats;
using MonsaEdu.Application.Features.Admin.Queries.GetPaymentMethodSettings;
using MonsaEdu.Application.Features.Admin.Queries.GetPlatformSettings;
using MonsaEdu.Application.Features.Admin.Queries.GetPendingParentLinks;
using MonsaEdu.Application.Features.Admin.Queries.GetPendingTeachers;
using MonsaEdu.Application.Features.Referrals.Queries.GetReferralsForAdmin;
using MonsaEdu.Application.Features.Admin.Queries.GetUsers;
using MonsaEdu.Application.Features.Lookups.Queries.GetSubjects;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = "AdminOrAbove")]
public class AdminController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public AdminController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    // ===== لوحة المعلومات =====

    [HttpGet("dashboard")]
    [Authorize(Policy = PermissionCodes.ReportsView)]
    public async Task<ActionResult<DashboardStatsDto>> GetDashboard()
        => Ok(await _mediator.Send(new GetDashboardStatsQuery()));

    // ===== المستخدمون =====

    [HttpGet("users")]
    [Authorize(Policy = PermissionCodes.UsersManage)]
    public async Task<ActionResult<List<UserListItemDto>>> GetUsers([FromQuery] GetUsersQuery query)
        => Ok(await _mediator.Send(query));

    // نفس فلاتر GetUsers بالظبط، بس من غير تصفح بالصفحات (كل النتائج المطابقة دفعة واحدة)
    // وبيرجع ملف CSV قابل للتحميل وفتحه في Excel بدل JSON
    [HttpGet("users/export")]
    [Authorize(Policy = PermissionCodes.UsersManage)]
    public async Task<IActionResult> ExportUsers([FromQuery] string? role, [FromQuery] bool? isActive, [FromQuery] string? search)
    {
        var users = await _mediator.Send(new GetUsersQuery(role, isActive, search, 1, int.MaxValue));
        var csv = CsvExporter.ToCsvBytes(
            ["المعرف", "الاسم", "البريد الإلكتروني", "الهاتف", "الأدوار", "الحالة", "تاريخ التسجيل"],
            users.Select(u => (IReadOnlyList<string?>)
            [
                u.Id.ToString(), u.FullName, u.Email, u.Phone,
                string.Join(" / ", u.Roles), u.IsActive ? "مفعّل" : "غير مفعّل",
                u.CreatedAt.ToString("yyyy-MM-dd")
            ]));
        return File(csv, "text/csv", $"users-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    [HttpPut("users/{userId:int}/toggle-active")]
    [Authorize(Policy = PermissionCodes.UsersManage)]
    public async Task<IActionResult> ToggleUserActive(int userId, [FromQuery] bool isActive)
    {
        var adminId = _profile.RequireUserId();
        await _mediator.Send(new ToggleUserActiveCommand(userId, isActive, adminId));
        return NoContent();
    }

    // ===== اعتماد المدرسين =====

    [HttpGet("teachers/pending")]
    [Authorize(Policy = PermissionCodes.UsersManage)]
    public async Task<ActionResult<List<PendingTeacherDto>>> GetPendingTeachers()
        => Ok(await _mediator.Send(new GetPendingTeachersQuery()));

    [HttpPut("teachers/{teacherId:int}/approve")]
    [Authorize(Policy = PermissionCodes.UsersManage)]
    public async Task<IActionResult> ApproveTeacher(int teacherId, [FromQuery] bool approve)
    {
        var adminId = _profile.RequireUserId();
        await _mediator.Send(new ApproveTeacherCommand(teacherId, approve, adminId));
        return NoContent();
    }

    // ===== ربط ولي الأمر بالطالب =====

    [HttpGet("parent-links/pending")]
    [Authorize(Policy = PermissionCodes.UsersManage)]
    public async Task<ActionResult<List<PendingParentLinkDto>>> GetPendingParentLinks()
        => Ok(await _mediator.Send(new GetPendingParentLinksQuery()));

    [HttpPut("parent-links/{linkId:int}/approve")]
    [Authorize(Policy = PermissionCodes.UsersManage)]
    public async Task<IActionResult> ApproveParentLink(int linkId, [FromQuery] bool approve)
    {
        await _mediator.Send(new ApproveParentStudentLinkCommand(linkId, approve));
        return NoContent();
    }

    // ===== مراجعة المحتوى =====

    [HttpGet("courses")]
    [Authorize(Policy = PermissionCodes.CoursesPublish)]
    public async Task<ActionResult<List<CourseForReviewDto>>> GetCoursesForReview([FromQuery] bool? pendingOnly)
        => Ok(await _mediator.Send(new GetCoursesForReviewQuery(pendingOnly)));

    [HttpPut("courses/{courseId:int}/publish")]
    [Authorize(Policy = PermissionCodes.CoursesPublish)]
    public async Task<IActionResult> PublishCourse(int courseId, [FromQuery] bool publish)
    {
        await _mediator.Send(new PublishCourseCommand(courseId, publish));
        return NoContent();
    }

    // ===== البيانات الجغرافية/المدارس =====

    [HttpPost("governorates")]
    [Authorize(Policy = PermissionCodes.GovernoratesManage)]
    public async Task<ActionResult<int>> CreateGovernorate(CreateGovernorateCommand command)
        => Ok(await _mediator.Send(command));

    [HttpPut("governorates/{id:int}")]
    [Authorize(Policy = PermissionCodes.GovernoratesManage)]
    public async Task<IActionResult> UpdateGovernorate(int id, [FromBody] UpdateGovernorateRequest request)
    {
        await _mediator.Send(new UpdateGovernorateCommand(id, request.Name));
        return NoContent();
    }

    [HttpDelete("governorates/{id:int}")]
    [Authorize(Policy = PermissionCodes.GovernoratesManage)]
    public async Task<IActionResult> DeleteGovernorate(int id)
    {
        await _mediator.Send(new DeleteGovernorateCommand(id));
        return NoContent();
    }

    [HttpPost("centers")]
    [Authorize(Policy = PermissionCodes.GovernoratesManage)]
    public async Task<ActionResult<int>> CreateCenter(CreateCenterCommand command)
        => Ok(await _mediator.Send(command));

    [HttpPut("centers/{id:int}")]
    [Authorize(Policy = PermissionCodes.GovernoratesManage)]
    public async Task<IActionResult> UpdateCenter(int id, [FromBody] UpdateCenterRequest request)
    {
        await _mediator.Send(new UpdateCenterCommand(id, request.GovernorateId, request.Name));
        return NoContent();
    }

    [HttpDelete("centers/{id:int}")]
    [Authorize(Policy = PermissionCodes.GovernoratesManage)]
    public async Task<IActionResult> DeleteCenter(int id)
    {
        await _mediator.Send(new DeleteCenterCommand(id));
        return NoContent();
    }

    // ===== المواد الدراسية =====

    [HttpGet("subjects")]
    public async Task<ActionResult<List<SubjectDto>>> GetSubjects([FromQuery] int? gradeId)
        => Ok(await _mediator.Send(new GetSubjectsQuery(gradeId)));

    [HttpPost("subjects")]
    public async Task<ActionResult<int>> CreateSubject(CreateSubjectCommand command)
        => Ok(await _mediator.Send(command));

    [HttpPut("subjects/{id:int}")]
    public async Task<IActionResult> UpdateSubject(int id, [FromBody] UpdateSubjectRequest request)
    {
        await _mediator.Send(new UpdateSubjectCommand(id, request.Name, request.GradeId));
        return NoContent();
    }

    [HttpDelete("subjects/{id:int}")]
    public async Task<IActionResult> DeleteSubject(int id)
    {
        await _mediator.Send(new DeleteSubjectCommand(id));
        return NoContent();
    }

    // ===== وسائل الدفع =====

    [HttpGet("payment-methods")]
    [Authorize(Policy = PermissionCodes.PaymentsManage)]
    public async Task<ActionResult<List<PaymentMethodSettingDto>>> GetPaymentMethodSettings()
        => Ok(await _mediator.Send(new GetPaymentMethodSettingsQuery()));

    [HttpPut("payment-methods")]
    [Authorize(Policy = PermissionCodes.PaymentsManage)]
    public async Task<IActionResult> UpsertPaymentMethodSetting(UpsertPaymentMethodSettingCommand command)
    {
        await _mediator.Send(command);
        return NoContent();
    }

    // ===== إعدادات عامة للمنصة (نسبة أتعاب المدرس..) =====

    [HttpGet("settings/platform")]
    [Authorize(Policy = PermissionCodes.PaymentsManage)]
    public async Task<ActionResult<PlatformSettingsDto>> GetPlatformSettings()
        => Ok(await _mediator.Send(new GetPlatformSettingsQuery()));

    [HttpPut("settings/platform")]
    [Authorize(Policy = PermissionCodes.PaymentsManage)]
    public async Task<IActionResult> UpdatePlatformSettings(UpdatePlatformSettingsCommand command)
    {
        await _mediator.Send(command);
        return NoContent();
    }

    // ===== الإعلانات =====

    [HttpGet("ads")]
    public async Task<ActionResult<List<AdItemDto>>> GetAds()
        => Ok(await _mediator.Send(new GetAdsQuery()));

    [HttpPost("ads")]
    public async Task<ActionResult<int>> CreateAd(CreateAdCommand command)
        => Ok(await _mediator.Send(command));

    [HttpPut("ads/{id:int}")]
    public async Task<IActionResult> UpdateAd(int id, [FromBody] UpdateAdRequest request)
    {
        await _mediator.Send(new UpdateAdCommand(
            id, request.Title, request.ImageUrl, request.LinkUrl, request.IsActive,
            request.DisplayOrder, request.StartDate, request.EndDate));
        return NoContent();
    }

    [HttpDelete("ads/{id:int}")]
    public async Task<IActionResult> DeleteAd(int id)
    {
        await _mediator.Send(new DeleteAdCommand(id));
        return NoContent();
    }

    // ===== سجل التدقيق =====

    [HttpGet("audit-logs")]
    [Authorize(Policy = "SuperAdminOnly")]
    public async Task<ActionResult<List<AuditLogItemDto>>> GetAuditLogs([FromQuery] GetAuditLogsQuery query)
        => Ok(await _mediator.Send(query));

    // ===== استخدام وتكلفة ميزات الذكاء الاصطناعي (بند 3.14) =====

    [HttpGet("ai-usage")]
    [Authorize(Policy = PermissionCodes.ReportsView)]
    public async Task<ActionResult<AiUsageSummaryDto>> GetAiUsageSummary([FromQuery] GetAiUsageSummaryQuery query)
        => Ok(await _mediator.Send(query));

    // نظرة عامة على نظام الإحالة لكل المنصة - لمتابعة/تدقيق الإدارة (راجع ReferralsController
    // لنقطة "إحالاتي" الخاصة بالطالب نفسه)
    [HttpGet("referrals")]
    [Authorize(Policy = PermissionCodes.ReportsView)]
    public async Task<ActionResult<List<AdminReferralItemDto>>> GetReferrals([FromQuery] GetReferralsForAdminQuery query)
        => Ok(await _mediator.Send(query));
}

public record UpdateSubjectRequest(string Name, int GradeId);

public record UpdateGovernorateRequest(string Name);

public record UpdateCenterRequest(int GovernorateId, string Name);

public record UpdateAdRequest(
    string Title, string? ImageUrl, string? LinkUrl, bool IsActive,
    int DisplayOrder, DateTime? StartDate, DateTime? EndDate);
