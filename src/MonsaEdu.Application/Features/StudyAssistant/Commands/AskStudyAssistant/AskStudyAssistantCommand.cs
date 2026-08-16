using MediatR;
using FluentValidation;
using MonsaEdu.Application.Common.Extensions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Admin.Queries.GetPlatformSettings;
using MonsaEdu.Domain.Constants;

namespace MonsaEdu.Application.Features.StudyAssistant.Commands.AskStudyAssistant;

// المساعد الدراسي التفاعلي (Chat) - بند 3.14 في وثيقة المتطلبات. مصمّم "بلا حالة" (Stateless)
// بقصد: مفيش أي تخزين لسجل المحادثة في قاعدة البيانات، الفرونت إند هو اللي بيحتفظ بالمحادثة الحالية
// في الذاكرة (React state) ويبعتها كاملة مع كل رسالة جديدة، تمامًا زي مبدأ "لا ذاكرة بين الاستدعاءات"
// الموضّح في تكامل Anthropic API. ده قرار يبسّط الميزة كتير ويتجنب أي تعقيد خصوصية/تخزين إضافي
// لمحادثات الطلاب من غير ما يأثر على جودة التجربة (المحادثة بتفضل شغالة طول الجلسة عادي)
public record ChatTurnInput(string Role, string Content);

public record AskStudyAssistantCommand(int StudentId, List<ChatTurnInput> History, string Message, string? CourseContext) : IRequest<AskStudyAssistantResult>;

public record AskStudyAssistantResult(bool IsAvailable, string? Reply);

public class AskStudyAssistantCommandValidator : AbstractValidator<AskStudyAssistantCommand>
{
    public AskStudyAssistantCommandValidator()
    {
        RuleFor(x => x.Message).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.History).Must(h => h.Count <= 40).WithMessage("سجل المحادثة طويل جدًا.");
    }
}

public class AskStudyAssistantCommandHandler : IRequestHandler<AskStudyAssistantCommand, AskStudyAssistantResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IStudyAssistantAiClient _aiClient;
    private readonly ISender _mediator;

    public AskStudyAssistantCommandHandler(IApplicationDbContext db, IStudyAssistantAiClient aiClient, ISender mediator)
    {
        _db = db;
        _aiClient = aiClient;
        _mediator = mediator;
    }

    public async Task<AskStudyAssistantResult> Handle(AskStudyAssistantCommand request, CancellationToken cancellationToken)
    {
        if (!_aiClient.IsEnabled)
        {
            await _db.RecordAiUsageAsync(AiUsageFeatureKeys.StudyAssistantChat, request.StudentId, "Student", wasSuccessful: false, cancellationToken);
            return new AskStudyAssistantResult(false, null);
        }

        var platformSettings = await _mediator.Send(new GetPlatformSettingsQuery(), cancellationToken);
        if (!platformSettings.StudyAssistantAiEnabled)
        {
            await _db.RecordAiUsageAsync(AiUsageFeatureKeys.StudyAssistantChat, request.StudentId, "Student", wasSuccessful: false, cancellationToken);
            return new AskStudyAssistantResult(false, null);
        }

        // بناخد آخر عدد محدود من الرسائل بس (حماية بسيطة من سجل ضخم مصطنع - راجع
        // StudyAssistantAiSettings.MaxHistoryTurns) بدل ما نبعت كل حاجة زي ما هي
        var trimmedHistory = request.History
            .TakeLast(40)
            .Select(h => new StudyAssistantChatTurn(h.Role, h.Content))
            .ToList();

        var aiRequest = new StudyAssistantChatRequest(trimmedHistory, request.Message, request.CourseContext);
        var reply = await _aiClient.AskAsync(aiRequest, cancellationToken);

        await _db.RecordAiUsageAsync(AiUsageFeatureKeys.StudyAssistantChat, request.StudentId, "Student", wasSuccessful: reply is not null, cancellationToken);

        return reply is null ? new AskStudyAssistantResult(false, null) : new AskStudyAssistantResult(true, reply);
    }
}
