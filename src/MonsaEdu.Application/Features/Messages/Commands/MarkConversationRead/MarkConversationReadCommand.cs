using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Messages.Commands.MarkConversationRead;

public record MarkConversationReadCommand(int ConversationId, int UserId) : IRequest<Unit>;

public class MarkConversationReadCommandHandler : IRequestHandler<MarkConversationReadCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public MarkConversationReadCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(MarkConversationReadCommand request, CancellationToken cancellationToken)
    {
        var conversation = await _db.Conversations.FirstOrDefaultAsync(c => c.Id == request.ConversationId, cancellationToken)
            ?? throw new NotFoundException(nameof(Conversation), request.ConversationId);

        if (conversation.User1Id != request.UserId && conversation.User2Id != request.UserId)
            throw new ForbiddenAccessException();

        var unread = await _db.Messages
            .Where(m => m.ConversationId == request.ConversationId && m.SenderId != request.UserId && !m.IsRead)
            .ToListAsync(cancellationToken);

        foreach (var message in unread)
            message.IsRead = true;

        if (unread.Count > 0)
            await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
