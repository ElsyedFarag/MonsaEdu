using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Notifications.Commands.SendNotification;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Jobs;

// مهمة مجدولة (يوميًا) - بتذكّر الطلاب اللي اشتراكهم هينتهي بعد 3 أيام بالظبط عشان يجدّدوا.
// النافذة محسوبة باليوم بالظبط (EndDate.Date == اليوم + 3) عشان كل اشتراك يوصله تذكير واحد بس
// طول ما المهمة بتشتغل مرة واحدة في اليوم - من غير الحاجة لأي حقل إضافي في قاعدة البيانات لتتبع الإرسال
public class SendSubscriptionExpiryRemindersJob
{
    private readonly IApplicationDbContext _db;
    private readonly ISender _mediator;

    public SendSubscriptionExpiryRemindersJob(IApplicationDbContext db, ISender mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var targetDate = DateTime.UtcNow.Date.AddDays(3);

        var expiringSoon = await _db.Subscriptions
            .Include(s => s.Student).ThenInclude(st => st.User)
            .Include(s => s.Course)
            .Where(s => s.Status == SubscriptionStatus.Active && s.EndDate.Date == targetDate)
            .ToListAsync(cancellationToken);

        foreach (var subscription in expiringSoon)
        {
            await _mediator.Send(new SendNotificationCommand(
                new List<int> { subscription.Student.User.Id },
                "اشتراكك هينتهي قريب",
                $"اشتراكك في مادة \"{subscription.Course.Title}\" هينتهي بعد 3 أيام. جدده دلوقتي عشان تفضل تقدر توصل لكل المحتوى.",
                NotificationChannel.Email), cancellationToken);
        }
    }
}
