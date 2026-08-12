using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Messages.Queries.GetMyConversations;

public record GetMyConversationsQuery(int UserId) : IRequest<List<ConversationSummaryDto>>;

public record ConversationSummaryDto(
    int ConversationId, int OtherUserId, string OtherUserName, string? OtherUserImageUrl,
    string? LastMessage, DateTime? LastMessageAt, int UnreadCount);

public class GetMyConversationsQueryHandler : IRequestHandler<GetMyConversationsQuery, List<ConversationSummaryDto>>
{
    private readonly IApplicationDbContext _db;

    public GetMyConversationsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<ConversationSummaryDto>> Handle(GetMyConversationsQuery request, CancellationToken cancellationToken)
    {
        var raw = await _db.Conversations
            .Where(c => c.User1Id == request.UserId || c.User2Id == request.UserId)
            .Select(c => new
            {
                c.Id,
                OtherUserId = c.User1Id == request.UserId ? c.User2Id : c.User1Id,
                OtherUserName = c.User1Id == request.UserId ? c.User2.FullName : c.User1.FullName,
                OtherUserImageUrl = c.User1Id == request.UserId ? c.User2.ProfileImageUrl : c.User1.ProfileImageUrl,
                LastMessage = c.Messages.OrderByDescending(m => m.SentAt).Select(m => m.Body).FirstOrDefault(),
                LastMessageAt = c.Messages.OrderByDescending(m => m.SentAt).Select(m => (DateTime?)m.SentAt).FirstOrDefault(),
                UnreadCount = c.Messages.Count(m => m.SenderId != request.UserId && !m.IsRead)
            })
            .ToListAsync(cancellationToken);

        return raw
            .OrderByDescending(c => c.LastMessageAt ?? DateTime.MinValue)
            .Select(c => new ConversationSummaryDto(
                c.Id, c.OtherUserId, c.OtherUserName, c.OtherUserImageUrl, c.LastMessage, c.LastMessageAt, c.UnreadCount))
            .ToList();
    }
}
