using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Messages.Queries.GetConversationMessages;

// بيرجّع الرسائل الأحدث أولًا (للـ Pagination من الأسفل للأعلى) - الفرونت إند بيعكس الترتيب وقت العرض
public record GetConversationMessagesQuery(int ConversationId, int RequestingUserId, int Page = 1, int PageSize = 30)
    : IRequest<List<MessageItemDto>>;

public record MessageItemDto(
    int Id, int ConversationId, int SenderId, string SenderName, string? SenderImageUrl,
    string? Body, string? AttachmentUrl, bool IsRead, DateTime SentAt);

public class GetConversationMessagesQueryHandler : IRequestHandler<GetConversationMessagesQuery, List<MessageItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetConversationMessagesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<MessageItemDto>> Handle(GetConversationMessagesQuery request, CancellationToken cancellationToken)
    {
        var conversation = await _db.Conversations.FirstOrDefaultAsync(c => c.Id == request.ConversationId, cancellationToken)
            ?? throw new NotFoundException(nameof(Conversation), request.ConversationId);

        if (conversation.User1Id != request.RequestingUserId && conversation.User2Id != request.RequestingUserId)
            throw new ForbiddenAccessException();

        return await _db.Messages
            .Where(m => m.ConversationId == request.ConversationId)
            .OrderByDescending(m => m.SentAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(m => new MessageItemDto(
                m.Id, m.ConversationId, m.SenderId, m.Sender.FullName, m.Sender.ProfileImageUrl,
                m.Body, m.AttachmentUrl, m.IsRead, m.SentAt))
            .ToListAsync(cancellationToken);
    }
}
