using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Notifications.Commands.SendNotification;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Jobs;

// مهمة مجدولة (كل 15 دقيقة) - بتذكّر الطلاب المشتركين إن بث مباشر هيبدأ قريب.
// النافذة (بعد 15-30 دقيقة من دلوقتي) متزامنة مع تردد تشغيل المهمة نفسه (كل 15 دقيقة)،
// فكل بث بيقع في نافذة تشغيلة واحدة بس وهو الوقت بيتحرك للقدام - من غير الحاجة لعلامة "اتبعت" في القاعدة
public class SendLiveSessionStartingReminderJob
{
    private readonly IApplicationDbContext _db;
    private readonly ISender _mediator;

    public SendLiveSessionStartingReminderJob(IApplicationDbContext db, ISender mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var windowStart = now.AddMinutes(15);
        var windowEnd = now.AddMinutes(30);

        var startingSoon = await _db.LiveSessions
            .Include(ls => ls.Course)
            .Where(ls => ls.Status == LiveSessionStatus.Scheduled && ls.ScheduledAt >= windowStart && ls.ScheduledAt < windowEnd)
            .ToListAsync(cancellationToken);

        foreach (var session in startingSoon)
        {
            var studentUserIds = await _db.Subscriptions
                .Where(s => s.CourseId == session.CourseId && s.Status == SubscriptionStatus.Active)
                .Select(s => s.Student.User.Id)
                .Distinct()
                .ToListAsync(cancellationToken);

            if (studentUserIds.Count == 0) continue;

            await _mediator.Send(new SendNotificationCommand(
                studentUserIds,
                "بث مباشر هيبدأ قريب",
                $"بث \"{session.Title}\" في مادة \"{session.Course.Title}\" هيبدأ الساعة {session.ScheduledAt:HH:mm}.",
                NotificationChannel.Email), cancellationToken);
        }
    }
}
