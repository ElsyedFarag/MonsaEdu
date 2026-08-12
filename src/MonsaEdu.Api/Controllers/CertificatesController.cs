using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Certificates.Commands.IssueCertificate;
using MonsaEdu.Application.Features.Certificates.Commands.RevokeCertificate;
using MonsaEdu.Application.Features.Certificates.Queries.GetCertificateById;
using MonsaEdu.Application.Features.Certificates.Queries.GetCourseCertificates;
using MonsaEdu.Application.Features.Certificates.Queries.GetMyCertificates;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CertificatesController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public CertificatesController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    // عامة (بدون تسجيل دخول) - صفحة تحقق من صحة الشهادة عن طريق رقمها
    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<CertificateVerificationDto>> Verify(int id)
        => Ok(await _mediator.Send(new GetCertificateByIdQuery(id)));

    [HttpGet("mine")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<List<MyCertificateDto>>> Mine()
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new GetMyCertificatesQuery(studentId)));
    }

    [HttpGet("course/{courseId:int}")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<CourseCertificatesDto>> ForCourse(int courseId)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new GetCourseCertificatesQuery(courseId, teacherId)));
    }

    public record IssueCertificateRequest(int CourseId, int StudentId, string? CertificateUrl);

    [HttpPost]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<int>> Issue(IssueCertificateRequest request)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new IssueCertificateCommand(request.CourseId, request.StudentId, teacherId, request.CertificateUrl)));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<IActionResult> Revoke(int id)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        await _mediator.Send(new RevokeCertificateCommand(id, teacherId));
        return NoContent();
    }
}
