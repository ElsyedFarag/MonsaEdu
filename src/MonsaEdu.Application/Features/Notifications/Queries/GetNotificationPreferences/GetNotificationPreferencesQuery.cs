using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Notifications.Queries.GetNotificationPreferences;

public record GetNotificationPreferencesQuery(int UserId) : IRequest<NotificationPreferencesDto>;

public record NotificationPreferencesDto(bool EmailEnabled, bool SmsEnabled, bool WhatsAppEnabled, bool PushEnabled);

public class GetNotificationPreferencesQueryHandler : IRequestHandler<GetNotificationPreferencesQuery, NotificationPreferencesDto>
{
    private readonly IApplicationDbContext _db;

    public GetNotificationPreferencesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<NotificationPreferencesDto> Handle(GetNotificationPreferencesQuery request, CancellationToken cancellationToken)
    {
        var pref = await _db.NotificationPreferences.FirstOrDefaultAsync(p => p.UserId == request.UserId, cancellationToken);

        // مفيش سجل لسه = كل القنوات مفعّلة افتراضيًا (نفس السلوك اللي بيعتمد عليه SendNotificationCommand)
        return pref is null
            ? new NotificationPreferencesDto(true, true, true, true)
            : new NotificationPreferencesDto(pref.EmailEnabled, pref.SmsEnabled, pref.WhatsAppEnabled, pref.PushEnabled);
    }
}
