using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Jobs;

// مهمة مجدولة (يوميًا) - بتنضّف بيانات مؤقتة قديمة مالهاش لازمة تتراكم في القاعدة على المدى الطويل:
// أكواد OTP القديمة (منتهية من فترة أو مُستخدمة بالفعل) ورموز التحديث الملغاة/المنتهية من زمان
public class CleanupExpiredDataJob
{
    private readonly IApplicationDbContext _db;

    public CleanupExpiredDataJob(IApplicationDbContext db) => _db = db;

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        // سايبين هامش يوم كامل بعد الانتهاء قبل الحذف، تحسبًا لأي حاجة محتاجة تتبع مؤقت
        var staleOtps = await _db.OtpCodes
            .Where(o => o.IsUsed || o.ExpiresAt < now.AddDays(-1))
            .ToListAsync(cancellationToken);
        _db.OtpCodes.RemoveRange(staleOtps);

        var staleTokens = await _db.RefreshTokens
            .Where(t => t.IsRevoked || t.ExpiresAt < now)
            .Where(t => t.CreatedAt < now.AddDays(-30))
            .ToListAsync(cancellationToken);
        _db.RefreshTokens.RemoveRange(staleTokens);

        if (staleOtps.Count > 0 || staleTokens.Count > 0)
            await _db.SaveChangesAsync(cancellationToken);
    }
}
