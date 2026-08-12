using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;
using MonsaEdu.Infrastructure.Persistence;

namespace MonsaEdu.Application.Tests.Payments;

public static class PaymentTestDataBuilder
{
    public const int StudentUserId = 100;
    public const int GradeId = 1;
    public const int SubjectId = 1;

    public record Seeded(
        Payment Payment,
        Teacher Teacher,
        Course Course,
        Subscription? Subscription,
        Student? Student);

    // عملية دفع ناجحة بسيطة (بدون اشتراك مرتبط، بدون رصيد إحالة مستخدم) - كافية لاختبار
    // أساسيات الاسترجاع (تغيير الحالة + خصم نصيب المدرس)
    public static async Task<Seeded> SeedSuccessfulPaymentAsync(
        ApplicationDbContext db,
        decimal amount = 1000m,
        decimal teacherInitialWallet = 5000m,
        bool withActiveSubscription = false,
        decimal referralCreditUsed = 0m)
    {
        var teacher = new Teacher
        {
            UserId = 999,
            IsApproved = true,
            WalletBalance = teacherInitialWallet,
            TotalEarnings = teacherInitialWallet,
        };

        var course = new Course
        {
            Teacher = teacher, // نسيب EF يربط TeacherId تلقائيًا (Relational Fixup) بدل ما نكتبه يدويًا
            SubjectId = SubjectId,
            GradeId = GradeId,
            Title = "مادة تجريبية",
            Price = amount,
            IsPublished = true,
        };
        db.Courses.Add(course);

        var payment = new Payment
        {
            UserId = StudentUserId,
            Amount = amount,
            Method = PaymentMethod.Card,
            Status = PaymentStatus.Success,
            Course = course,
            ReferralCreditUsed = referralCreditUsed,
        };
        db.Payments.Add(payment);
        await db.SaveChangesAsync();

        Student? student = null;
        Subscription? subscription = null;
        if (withActiveSubscription || referralCreditUsed > 0)
        {
            student = new Student
            {
                UserId = StudentUserId,
                GradeId = GradeId,
                ReferralCode = "REF123",
                WalletBalance = 0,
            };
            db.Students.Add(student);
            await db.SaveChangesAsync();
        }

        if (withActiveSubscription)
        {
            subscription = new Subscription
            {
                StudentId = student!.Id,
                CourseId = course.Id,
                PlanId = 1,
                PaymentId = payment.Id,
                StartDate = DateTime.UtcNow.AddDays(-1),
                EndDate = DateTime.UtcNow.AddDays(29),
                Status = SubscriptionStatus.Active,
            };
            db.Subscriptions.Add(subscription);
            await db.SaveChangesAsync();
        }

        return new Seeded(payment, teacher, course, subscription, student);
    }

    // إحالة اتكافأت بالفعل من دفعة معيّنة (سيناريو "الاسترجاع بيلغي مكافأة الإحالة")
    public static async Task<Referral> SeedRewardedReferralAsync(
        ApplicationDbContext db, int triggeringPaymentId, decimal rewardAmount = 50m)
    {
        var referrerStudent = new Student
        {
            UserId = 555,
            GradeId = GradeId,
            ReferralCode = "REFERRER1",
            WalletBalance = rewardAmount, // افتراض إنه لسه معاه المكافأة، ما سحبهاش
        };
        db.Students.Add(referrerStudent);
        await db.SaveChangesAsync();

        var referral = new Referral
        {
            ReferrerStudent = referrerStudent,
            ReferredUserId = StudentUserId,
            ReferralCodeUsed = referrerStudent.ReferralCode,
            Status = ReferralStatus.Rewarded,
            RewardedAt = DateTime.UtcNow.AddDays(-1),
            TriggeringPaymentId = triggeringPaymentId,
            RewardAmount = rewardAmount,
        };
        db.Referrals.Add(referral);
        await db.SaveChangesAsync();

        return referral;
    }
}
