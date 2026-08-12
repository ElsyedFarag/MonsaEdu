using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Messages.Commands.SendMessage;

public record SendMessageCommand(int ConversationId, int SenderId, string? Body, string? AttachmentUrl) : IRequest<MessageDto>;

public record MessageDto(
    int Id, int ConversationId, int SenderId, string SenderName, string? SenderImageUrl,
    string? Body, string? AttachmentUrl, bool IsRead, DateTime SentAt);

public class SendMessageCommandValidator : AbstractValidator<SendMessageCommand>
{
    public SendMessageCommandValidator()
    {
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.Body) || !string.IsNullOrWhiteSpace(x.AttachmentUrl))
            .WithMessage("الرسالة لازم تحتوي على نص أو مرفق.");
        RuleFor(x => x.Body).MaximumLength(4000);
    }
}

public class SendMessageCommandHandler : IRequestHandler<SendMessageCommand, MessageDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IChatNotifier _chatNotifier;

    public SendMessageCommandHandler(IApplicationDbContext db, IChatNotifier chatNotifier)
    {
        _db = db;
        _chatNotifier = chatNotifier;
    }

    public async Task<MessageDto> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        var conversation = await _db.Conversations.FirstOrDefaultAsync(c => c.Id == request.ConversationId, cancellationToken)
            ?? throw new NotFoundException(nameof(Conversation), request.ConversationId);

        if (conversation.User1Id != request.SenderId && conversation.User2Id != request.SenderId)
            throw new ForbiddenAccessException();

        var sender = await _db.Users.FirstAsync(u => u.Id == request.SenderId, cancellationToken);

        var message = new Message
        {
            ConversationId = conversation.Id,
            SenderId = request.SenderId,
            Body = request.Body,
            AttachmentUrl = request.AttachmentUrl,
            IsRead = false,
            SentAt = DateTime.UtcNow
        };

        _db.Messages.Add(message);
        conversation.UpdatedAt = DateTime.UtcNow;

        var recipientId = conversation.User1Id == request.SenderId ? conversation.User2Id : conversation.User1Id;

        // إشعار داخل التطبيق دايمًا مع الرسالة (بيظهر في جرس الإشعارات زي أي إشعار تاني)
        _db.Notifications.Add(new Notification
        {
            UserId = recipientId,
            Title = $"رسالة جديدة من {sender.FullName}",
            Body = string.IsNullOrWhiteSpace(request.Body)
                ? "أرسل مرفقًا"
                : (request.Body.Length > 100 ? request.Body[..100] + "…" : request.Body),
            Channel = NotificationChannel.InApp,
            IsRead = false
        });

        await _db.SaveChangesAsync(cancellationToken);

        var dto = new MessageDto(
            message.Id, conversation.Id, sender.Id, sender.FullName, sender.ProfileImageUrl,
            message.Body, message.AttachmentUrl, message.IsRead, message.SentAt);

        // بث فوري عبر SignalR للمستقبل لو كان متصل دلوقتي (لو مش متصل، الرسالة موجودة أصلاً في قاعدة البيانات وهيشوفها لما يفتح المحادثة)
        await _chatNotifier.NotifyNewMessageAsync(recipientId, dto, cancellationToken);

        return dto;
    }
}
