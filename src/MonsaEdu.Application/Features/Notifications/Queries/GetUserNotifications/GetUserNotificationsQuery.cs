using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Notifications.Queries.GetUserNotifications;

public record GetUserNotificationsQuery(int UserId, int Page = 1, int PageSize = 20) : IRequest<List<NotificationItemDto>>;

public record NotificationItemDto(int Id, string Title, string? Body, NotificationChannel Channel, bool IsRead, DateTime CreatedAt);

public class GetUserNotificationsQueryHandler : IRequestHandler<GetUserNotificationsQuery, List<NotificationItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetUserNotificationsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<NotificationItemDto>> Handle(GetUserNotificationsQuery request, CancellationToken cancellationToken)
    {
        return await _db.Notifications
            .Where(n => n.UserId == request.UserId)
            .OrderByDescending(n => n.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(n => new NotificationItemDto(n.Id, n.Title, n.Body, n.Channel, n.IsRead, n.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
