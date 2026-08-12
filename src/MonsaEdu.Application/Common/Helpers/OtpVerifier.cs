using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Common.Helpers;

// بيدوّر على أول كود تحقق (OtpCode) صالح بيطابق الكود اللي المستخدم أدخله، بعد فك الـ Hash
// (BCrypt عن طريق IPasswordHasher - نفس المستخدم لكلمة المرور بالظبط) - مستخدم من كل حتة بتتحقق
// من كود OTP (2FA، تأكيد بريد/هاتف، استعادة كلمة مرور) عشان يفضل السلوك متسق في مكان واحد.
//
// ⚠️ ليه مش زي HashRefreshToken (SHA256 عادي من غير Salt)؟ لأن الـ Refresh Token عشوائي 512 بت
// (مساحة بحث ضخمة جدًا)، فالتخمين مستحيل عمليًا حتى لو الهاش سريع. لكن كود OTP هنا رقمي من 6
// خانات بس (مليون احتمال) - هاش سريع زي SHA256 هيخلي أي حد وصل لقاعدة البيانات يقدر يجرّب المليون
// احتمال في أجزاء من الثانية ويلاقي الكود الأصلي (Rainbow Table بسيطة). BCrypt (بطيء عمدًا +
// Salt عشوائي مختلف لكل صف) بيخلي التجربة الكاملة تاخد وقت غير عملي، وده سبب استخدامنا لـ
// IPasswordHasher هنا برضو بدل هاش عادي - حتى لو النتيجة إننا مش قادرين نستعلم بالكود مباشرة
// في SQL (WHERE Code = ...) لازم نجيب كل المرشّحين الصالحين (عادة صف واحد أو اتنين بسبب الـ
// Rate Limiting على إرسال الكود) ونتحقق من كل واحد في الذاكرة.
public static class OtpVerifier
{
    public static async Task<OtpCode?> FindValidAsync(
        IApplicationDbContext db, IPasswordHasher hasher, int userId, string purpose, string code, CancellationToken cancellationToken)
    {
        var candidates = await db.OtpCodes
            .Where(o => o.UserId == userId && o.Purpose == purpose && !o.IsUsed && o.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(cancellationToken);

        // try/catch دفاعي هنا: أي صف قديم اتخزن قبل التحديث ده (لو موجود، كود Plaintext مش BCrypt
        // Hash) هيخلي BCrypt.Verify يرمي استثناء (تنسيق مش متوقع) بدل false عادي - بنتعامل معاه
        // كـ "مش متطابق" بدل ما نوقف عملية التحقق كلها بسبب صف واحد قديم منتهي الصلاحية أصلًا خلال دقايق
        foreach (var candidate in candidates)
        {
            try
            {
                if (hasher.Verify(code, candidate.Code)) return candidate;
            }
            catch
            {
                // تجاهل وكمّل للمرشّح التالي
            }
        }

        return null;
    }
}
