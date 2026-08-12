using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Notifications.Queries.GetUnreadCount;

public record GetUnreadNotificationsCountQuery(int UserId) : IRequest<int>;

public class GetUnreadNotificationsCountQueryHandler : IRequestHandler<GetUnreadNotificationsCountQuery, int>
{
    private readonly IApplicationDbContext _db;

    public GetUnreadNotificationsCountQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(GetUnreadNotificationsCountQuery request, CancellationToken cancellationToken)
    {
        return await _db.Notifications.CountAsync(n => n.UserId == request.UserId && !n.IsRead, cancellationToken);
    }
}
