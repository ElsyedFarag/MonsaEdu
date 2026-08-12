using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Notifications.Commands.MarkAllNotificationsRead;
using MonsaEdu.Application.Features.Notifications.Commands.MarkNotificationRead;
using MonsaEdu.Application.Features.Notifications.Commands.SendNotification;
using MonsaEdu.Application.Features.Notifications.Commands.UpdateNotificationPreferences;
using MonsaEdu.Application.Features.Notifications.Queries.GetNotificationPreferences;
using MonsaEdu.Application.Features.Notifications.Queries.GetUnreadCount;
using MonsaEdu.Application.Features.Notifications.Queries.GetUserNotifications;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public NotificationsController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    // كل مستخدم يشوف إشعاراته هو بس - مفيش userId جاي من العميل هنا خالص
    [HttpGet("mine")]
    public async Task<ActionResult<List<NotificationItemDto>>> GetMine([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var userId = _profile.RequireUserId();
        return Ok(await _mediator.Send(new GetUserNotificationsQuery(userId, page, pageSize)));
    }

    [HttpGet("mine/unread-count")]
    public async Task<ActionResult<int>> GetMyUnreadCount()
    {
        var userId = _profile.RequireUserId();
        return Ok(await _mediator.Send(new GetUnreadNotificationsCountQuery(userId)));
    }

    [HttpPut("{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id)
    {
        var userId = _profile.RequireUserId();
        await _mediator.Send(new MarkNotificationReadCommand(id, userId));
        return NoContent();
    }

    [HttpPut("read-all")]
    public async Task<ActionResult<int>> MarkAllRead()
    {
        var userId = _profile.RequireUserId();
        return Ok(await _mediator.Send(new MarkAllNotificationsReadCommand(userId)));
    }

    public record UpdatePreferencesRequest(bool EmailEnabled, bool SmsEnabled, bool WhatsAppEnabled, bool PushEnabled);

    [HttpGet("preferences")]
    public async Task<ActionResult<NotificationPreferencesDto>> GetPreferences()
    {
        var userId = _profile.RequireUserId();
        return Ok(await _mediator.Send(new GetNotificationPreferencesQuery(userId)));
    }

    [HttpPut("preferences")]
    public async Task<IActionResult> UpdatePreferences(UpdatePreferencesRequest request)
    {
        var userId = _profile.RequireUserId();
        await _mediator.Send(new UpdateNotificationPreferencesCommand(
            userId, request.EmailEnabled, request.SmsEnabled, request.WhatsAppEnabled, request.PushEnabled));
        return NoContent();
    }

    // للاستخدام الداخلي من النظام (مثلاً بعد تصحيح امتحان أو نشر مادة جديدة) - محصور على الإدارة
    [HttpPost("send")]
    [Authorize(Policy = "AdminOrAbove")]
    public async Task<IActionResult> Send(SendNotificationCommand command)
    {
        await _mediator.Send(command);
        return NoContent();
    }
}
