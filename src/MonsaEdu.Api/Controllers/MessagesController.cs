using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Messages.Commands.MarkConversationRead;
using MonsaEdu.Application.Features.Messages.Commands.SendMessage;
using MonsaEdu.Application.Features.Messages.Commands.StartConversation;
using MonsaEdu.Application.Features.Messages.Queries.GetConversationMessages;
using MonsaEdu.Application.Features.Messages.Queries.GetMessageableContacts;
using MonsaEdu.Application.Features.Messages.Queries.GetMyConversations;
using MonsaEdu.Application.Features.Messages.Queries.GetUnreadMessagesCount;

namespace MonsaEdu.Api.Controllers;

// الرسائل المباشرة: طالب↔مدرس (لو بينهم اشتراك فعلي)، وأي حد↔الإدارة.
// الهوية دايمًا بتتاخد من التوكن (_profile.RequireUserId())، مفيش userId جاي من العميل في أي نداء هنا.
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MessagesController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public MessagesController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    // قائمة الأشخاص المسموح بدء محادثة معاهم (لعرضها في زر "محادثة جديدة")
    [HttpGet("contacts")]
    public async Task<ActionResult<List<ContactDto>>> GetContacts()
        => Ok(await _mediator.Send(new GetMessageableContactsQuery(_profile.RequireUserId())));

    [HttpGet("conversations")]
    public async Task<ActionResult<List<ConversationSummaryDto>>> GetMyConversations()
        => Ok(await _mediator.Send(new GetMyConversationsQuery(_profile.RequireUserId())));

    // بيبدأ محادثة جديدة أو بيرجّع رقم المحادثة الموجودة لو أصلاً موجودة
    [HttpPost("conversations")]
    public async Task<ActionResult<int>> StartConversation([FromBody] StartConversationRequest request)
        => Ok(await _mediator.Send(new StartConversationCommand(_profile.RequireUserId(), request.TargetUserId)));

    [HttpGet("conversations/{id:int}/messages")]
    public async Task<ActionResult<List<MessageItemDto>>> GetMessages(int id, [FromQuery] int page = 1, [FromQuery] int pageSize = 30)
        => Ok(await _mediator.Send(new GetConversationMessagesQuery(id, _profile.RequireUserId(), page, pageSize)));

    [HttpPost("conversations/{id:int}/messages")]
    public async Task<ActionResult<MessageDto>> SendMessage(int id, [FromBody] SendMessageRequest request)
        => Ok(await _mediator.Send(new SendMessageCommand(id, _profile.RequireUserId(), request.Body, request.AttachmentUrl)));

    [HttpPut("conversations/{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id)
    {
        await _mediator.Send(new MarkConversationReadCommand(id, _profile.RequireUserId()));
        return NoContent();
    }

    // عدد الرسائل غير المقروءة الإجمالي (لعرضه كـ Badge بجانب أيقونة الرسائل في شريط التنقل)
    [HttpGet("unread-count")]
    public async Task<ActionResult<int>> GetUnreadCount()
        => Ok(await _mediator.Send(new GetUnreadMessagesCountQuery(_profile.RequireUserId())));
}

public record StartConversationRequest(int TargetUserId);
public record SendMessageRequest(string? Body, string? AttachmentUrl);
