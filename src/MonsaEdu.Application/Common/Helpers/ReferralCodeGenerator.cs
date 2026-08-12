using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Common.Helpers;

// بيولّد كود إحالة فريد قصير وسهل المشاركة (8 حروف/أرقام، مستبعد منها الحروف اللي بتتلخبط بصريًا
// زي O/0 و I/1) - بيتأكد من عدم التكرار فعليًا في قاعدة البيانات قبل ما يرجّعه (احتمال التصادم ضئيل
// جدًا مع 8 خانات، لكن التحقق أرخص بكتير من التعامل مع خطأ Unique Constraint بعد الحفظ)
public static class ReferralCodeGenerator
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int Length = 8;
    private const int MaxAttempts = 10;

    public static async Task<string> GenerateUniqueAsync(IApplicationDbContext db, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var code = Generate();
            var exists = await db.Students.AnyAsync(s => s.ReferralCode == code, cancellationToken);
            if (!exists)
                return code;
        }

        // احتياطي نظري بس (شبه مستحيل نوصله) - لو كل المحاولات اتصادمت، نضيف جزء عشوائي إضافي لضمان التفرد
        return Generate() + Random.Shared.Next(10, 99);
    }

    private static string Generate()
    {
        Span<char> buffer = stackalloc char[Length];
        for (var i = 0; i < Length; i++)
            buffer[i] = Alphabet[Random.Shared.Next(Alphabet.Length)];
        return new string(buffer);
    }
}
