using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Jobs;

// مهمة مجدولة (يوميًا) - بتحوّل حالة الاشتراكات اللي عدّى تاريخها من Active لـ Expired.
// مش لازمة لضبط الصلاحيات (كل فحوصات الوصول أصلًا بتتأكد من EndDate مباشرة)، لكنها لازمة عشان
// تقارير الإدارة (عدد الاشتراكات الفعّالة) تفضل دقيقة، ولو حبيت تبني عليها منطق "تجديد" لاحقًا.
//
// كلاس Hangfire-agnostic بالكامل (مفيش أي using لمكتبة Hangfire هنا) - التسجيل والجدولة الفعلية
// بتتم من مشروع الـ Api (composition root) في Program.cs
public class ExpireSubscriptionsJob
{
    private readonly IApplicationDbContext _db;

    public ExpireSubscriptionsJob(IApplicationDbContext db) => _db = db;

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var expired = await _db.Subscriptions
            .Where(s => s.Status == SubscriptionStatus.Active && s.EndDate < now)
            .ToListAsync(cancellationToken);

        foreach (var subscription in expired)
            subscription.Status = SubscriptionStatus.Expired;

        if (expired.Count > 0)
            await _db.SaveChangesAsync(cancellationToken);
    }
}
