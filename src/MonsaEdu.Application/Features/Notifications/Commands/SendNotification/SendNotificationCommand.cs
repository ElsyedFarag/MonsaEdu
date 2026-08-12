using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Notifications.Commands.SendNotification;

// إرسال إشعار لمستخدم واحد أو أكثر - بيسجله كإشعار داخل التطبيق دايمًا،
// وبيحاول كمان يرسله عبر القناة المطلوبة (Email/SMS/Push/WhatsApp) لو مختلفة عن InApp
public record SendNotificationCommand(
    List<int> UserIds,
    string Title,
    string? Body,
    NotificationChannel Channel
) : IRequest<Unit>;

public class SendNotificationCommandValidator : AbstractValidator<SendNotificationCommand>
{
    public SendNotificationCommandValidator()
    {
        RuleFor(x => x.UserIds).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
    }
}

public class SendNotificationCommandHandler : IRequestHandler<SendNotificationCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly INotificationDispatcher _dispatcher;

    public SendNotificationCommandHandler(IApplicationDbContext db, INotificationDispatcher dispatcher)
    {
        _db = db;
        _dispatcher = dispatcher;
    }

    public async Task<Unit> Handle(SendNotificationCommand request, CancellationToken cancellationToken)
    {
        var users = await _db.Users
            .Where(u => request.UserIds.Contains(u.Id))
            .ToListAsync(cancellationToken);

        foreach (var user in users)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = user.Id,
                Title = request.Title,
                Body = request.Body,
                Channel = request.Channel,
                IsRead = false
            });
        }

        await _db.SaveChangesAsync(cancellationToken);

        // تحميل تفضيلات المستخدمين اللي عندهم سجل تفضيلات محفوظ - اللي معندوش سجل (لسه ماعدّلش
        // إعداداته) بنعتبره موافق على كل القنوات افتراضيًا (Opt-out مش Opt-in)
        var preferences = await _db.NotificationPreferences
            .Where(p => request.UserIds.Contains(p.UserId))
            .ToDictionaryAsync(p => p.UserId, cancellationToken);

        bool IsChannelAllowed(int userId, NotificationChannel channel)
        {
            if (!preferences.TryGetValue(userId, out var pref)) return true;
            return channel switch
            {
                NotificationChannel.Email => pref.EmailEnabled,
                NotificationChannel.SMS => pref.SmsEnabled,
                NotificationChannel.WhatsApp => pref.WhatsAppEnabled,
                NotificationChannel.Push => pref.PushEnabled,
                _ => true, // InApp دايمًا مسموح - مش قابل للتعطيل
            };
        }

        // إرسال فعلي عبر القناة الخارجية (لو مش إشعار داخلي فقط) - بيفشل بصمت لو القناة مش متاحة للمستخدم
        foreach (var user in users)
        {
            if (!IsChannelAllowed(user.Id, request.Channel)) continue;

            try
            {
                switch (request.Channel)
                {
                    case NotificationChannel.Email when user.Email is not null:
                        await _dispatcher.SendEmailAsync(user.Email, request.Title, request.Body ?? string.Empty, cancellationToken);
                        break;
                    case NotificationChannel.SMS when user.Phone is not null:
                        await _dispatcher.SendSmsAsync(user.Phone, request.Body ?? request.Title, cancellationToken);
                        break;
                    case NotificationChannel.WhatsApp when user.Phone is not null:
                        await _dispatcher.SendWhatsAppAsync(user.Phone, request.Body ?? request.Title, cancellationToken);
                        break;
                    case NotificationChannel.Push:
                        await _dispatcher.SendPushAsync(user.Id, request.Title, request.Body ?? string.Empty, cancellationToken);
                        break;
                }
            }
            catch
            {
                // فشل إرسال القناة الخارجية ميوقفش العملية - الإشعار الداخلي (InApp) اتسجل بالفعل
            }
        }

        return Unit.Value;
    }
}
