using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.StudyAssistant.Commands.AskStudyAssistant;
using MonsaEdu.Application.Features.StudyAssistant.Commands.GenerateStudyPlan;

namespace MonsaEdu.Api.Controllers;

// المساعد الدراسي بالذكاء الاصطناعي للطالب (بند 3.14 في وثيقة المتطلبات): محادثة تفاعلية عامة +
// اقتراح خطة مذاكرة مبنية على أداء الطالب الفعلي. الاتنين "اقتراحات" بس ومفيش تخزين لأي منهم -
// راجع الشرح في AskStudyAssistantCommand عن سبب تصميم المحادثة "بلا حالة" (Stateless)
[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "StudentOnly")]
public class StudyAssistantController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public StudyAssistantController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    public record ChatTurnRequest(string Role, string Content);

    public record AskRequest(List<ChatTurnRequest> History, string Message, string? CourseContext);

    [HttpPost("ask")]
    [EnableRateLimiting("AiChatPolicy")]
    public async Task<ActionResult<AskStudyAssistantResult>> Ask(AskRequest request)
    {
        var studentId = await _profile.RequireStudentIdAsync();
        var history = request.History.Select(h => new ChatTurnInput(h.Role, h.Content)).ToList();
        var command = new AskStudyAssistantCommand(studentId, history, request.Message, request.CourseContext);
        return Ok(await _mediator.Send(command));
    }

    // خطة مذاكرة مقترحة بناءً على أداء الطالب الحالي (الدرجات + الحضور) - بتتحسب من جديد
    // في كل مرة (مفيش تخزين)، عشان تعكس أحدث درجاته دايمًا
    [HttpPost("study-plan")]
    [EnableRateLimiting("AiGenerationPolicy")]
    public async Task<ActionResult<GenerateStudyPlanResult>> GenerateStudyPlan()
    {
        var studentId = await _profile.RequireStudentIdAsync();
        return Ok(await _mediator.Send(new GenerateStudyPlanCommand(studentId)));
    }
}
