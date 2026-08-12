using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Messages.Queries.GetUnreadMessagesCount;

public record GetUnreadMessagesCountQuery(int UserId) : IRequest<int>;

public class GetUnreadMessagesCountQueryHandler : IRequestHandler<GetUnreadMessagesCountQuery, int>
{
    private readonly IApplicationDbContext _db;

    public GetUnreadMessagesCountQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(GetUnreadMessagesCountQuery request, CancellationToken cancellationToken)
    {
        return await _db.Messages.CountAsync(m =>
            m.SenderId != request.UserId &&
            !m.IsRead &&
            (m.Conversation.User1Id == request.UserId || m.Conversation.User2Id == request.UserId),
            cancellationToken);
    }
}
