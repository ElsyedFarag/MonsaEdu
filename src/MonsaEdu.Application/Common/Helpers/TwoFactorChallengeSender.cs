using System.Security.Cryptography;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Common.Helpers;

// بيولّد كود 2FA من 6 أرقام ويبعته على بريد المستخدم - بيتنادى من LoginCommandHandler (أول
// محاولة دخول لحساب محتاج 2FA) ومن ResendTwoFactorCodeCommandHandler (زر "إعادة إرسال الكود").
// نفس نمط SendEmailVerificationCommandHandler بالظبط بس بسبب/مدة صلاحية مختلفين (Login2FA/10 دقايق
// بدل EmailVerify/15 دقيقة - مدة أقصر عمدًا لأنه كود حساس بيفتح جلسة كاملة، مش مجرد تأكيد بريد)
public static class TwoFactorChallengeSender
{
    public const string Purpose = "Login2FA";
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(10);

    public static async Task SendAsync(
        IApplicationDbContext db, INotificationDispatcher dispatcher, IPasswordHasher hasher, User user, CancellationToken cancellationToken)
    {
        var code = RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString();

        // بنخزن Hash الكود بس (BCrypt، زي كلمة المرور بالظبط) مش الكود نفسه Plaintext - عشان لو
        // حد وصل لقاعدة البيانات ميقدرش يستخدم أي كود لسه صالح (لحد 10 دقايق) لفتح جلسة حد تاني.
        // راجع OtpVerifier.FindValidAsync لشرح ليه ده مختلف عن HashRefreshToken (SHA256 عادي)
        db.OtpCodes.Add(new OtpCode
        {
            UserId = user.Id,
            Code = hasher.Hash(code),
            Purpose = Purpose,
            ExpiresAt = DateTime.UtcNow.Add(CodeLifetime),
            IsUsed = false
        });
        await db.SaveChangesAsync(cancellationToken);

        // لو حساب من غير بريد إلكتروني (نادر لأدوار Admin/Teacher لكن ممكن نظريًا)، الكود بيتسجل
        // في القاعدة برضو لكن مفيش قناة نبعته بيها - عملية غير حرجة زي SendEmailVerificationCommandHandler
        if (!string.IsNullOrEmpty(user.Email))
        {
            await dispatcher.SendEmailAsync(
                user.Email,
                "كود تسجيل الدخول (تحقق بخطوتين)",
                $"كود الدخول لحسابك هو: {code}\nصالح لمدة 10 دقائق. لو ما حاولتش تدخل حسابك، تجاهل الرسالة دي ويُفضّل تغيّر كلمة المرور.",
                cancellationToken);
        }
    }
}
