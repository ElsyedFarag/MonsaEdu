using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Notifications.Commands.UpdateNotificationPreferences;

public record UpdateNotificationPreferencesCommand(
    int UserId, bool EmailEnabled, bool SmsEnabled, bool WhatsAppEnabled, bool PushEnabled) : IRequest<Unit>;

public class UpdateNotificationPreferencesCommandHandler : IRequestHandler<UpdateNotificationPreferencesCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public UpdateNotificationPreferencesCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(UpdateNotificationPreferencesCommand request, CancellationToken cancellationToken)
    {
        var pref = await _db.NotificationPreferences.FirstOrDefaultAsync(p => p.UserId == request.UserId, cancellationToken);
        if (pref is null)
        {
            pref = new NotificationPreference { UserId = request.UserId };
            _db.NotificationPreferences.Add(pref);
        }

        pref.EmailEnabled = request.EmailEnabled;
        pref.SmsEnabled = request.SmsEnabled;
        pref.WhatsAppEnabled = request.WhatsAppEnabled;
        pref.PushEnabled = request.PushEnabled;

        await _db.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
