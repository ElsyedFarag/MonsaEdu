using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;
using MonsaEdu.Infrastructure.Persistence;

namespace MonsaEdu.Application.Tests.Payments;

// بيانات تأسيسية لاختبارات InitiatePaymentCommand و ConfirmPaymentCommand - دورة حياة الدفع
// الكاملة (عكس PaymentTestDataBuilder اللي مخصص لسيناريوهات الاسترجاع بعد نجاح الدفعة بالفعل)
public static class PaymentFlowTestDataBuilder
{
    public const int UserId = 200;
    public const int GradeId = 1;
    public const int SubjectId = 1;
    public const int PlanId = 1;
    public const int PlanDurationMonths = 1;

    public record Seeded(User User, Student Student, Course Course, Teacher Teacher, SubscriptionPlan Plan);

    public static async Task<Seeded> SeedVerifiedUserWithCourseAsync(
        ApplicationDbContext db,
        decimal coursePrice = 1000m,
        bool isEmailVerified = true,
        bool isPhoneVerified = false,
        decimal studentWalletBalance = 0m)
    {
        var user = new User
        {
            FullName = "طالب تجريبي",
            Email = "student@monsaedu.com",
            PasswordHash = "hashed:P@ssw0rd",
            IsEmailVerified = isEmailVerified,
            IsPhoneVerified = isPhoneVerified,
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var student = new Student
        {
            UserId = user.Id,
            GradeId = GradeId,
            ReferralCode = "STUD1234",
            WalletBalance = studentWalletBalance,
        };
        db.Students.Add(student);

        var teacher = new Teacher { UserId = 999, IsApproved = true };
        var course = new Course
        {
            Teacher = teacher,
            SubjectId = SubjectId,
            GradeId = GradeId,
            Title = "مادة تجريبية",
            Price = coursePrice,
            IsPublished = true,
        };
        db.Courses.Add(course);

        var plan = new SubscriptionPlan { Id = PlanId, Name = "شهري", DurationMonths = PlanDurationMonths };
        db.SubscriptionPlans.Add(plan);

        await db.SaveChangesAsync();

        return new Seeded(user, student, course, teacher, plan);
    }

    public static async Task<Coupon> SeedCouponAsync(
        ApplicationDbContext db,
        string code = "SAVE10",
        DiscountType discountType = DiscountType.Percentage,
        decimal discountValue = 10m,
        int? courseId = null,
        int? maxUsage = null,
        int usedCount = 0,
        DateTime? expiryDate = null,
        bool isActive = true)
    {
        var coupon = new Coupon
        {
            Code = code,
            DiscountType = discountType,
            DiscountValue = discountValue,
            CourseId = courseId,
            MaxUsage = maxUsage,
            UsedCount = usedCount,
            ExpiryDate = expiryDate,
            IsActive = isActive,
        };
        db.Coupons.Add(coupon);
        await db.SaveChangesAsync();
        return coupon;
    }

    // سجل إحالة Pending بيربط المستخدم الحالي (UserId) بطالب مُحيل تاني - لاختبار خصم/مكافأة الإحالة
    public static async Task<Referral> SeedPendingReferralAsync(ApplicationDbContext db, int referredUserId = UserId)
    {
        var referrerStudent = new Student
        {
            UserId = 777,
            GradeId = GradeId,
            ReferralCode = "REFERRER9",
            WalletBalance = 0,
        };
        db.Students.Add(referrerStudent);
        await db.SaveChangesAsync();

        var referral = new Referral
        {
            ReferrerStudent = referrerStudent,
            ReferredUserId = referredUserId,
            ReferralCodeUsed = referrerStudent.ReferralCode,
            Status = ReferralStatus.Pending,
        };
        db.Referrals.Add(referral);
        await db.SaveChangesAsync();

        return referral;
    }

    // سجل دفع Pending جاهز لاختبار ConfirmPaymentCommand مباشرة (بدون المرور بـ InitiatePayment)
    public static async Task<Payment> SeedPendingPaymentAsync(
        ApplicationDbContext db, int userId, int courseId, int planId = PlanId,
        decimal amount = 1000m, decimal referralCreditUsed = 0m, int? couponId = null)
    {
        var payment = new Payment
        {
            UserId = userId,
            Amount = amount,
            Method = PaymentMethod.Card,
            Status = PaymentStatus.Pending,
            CourseId = courseId,
            PlanId = planId,
            ReferralCreditUsed = referralCreditUsed,
            CouponId = couponId,
        };
        db.Payments.Add(payment);
        await db.SaveChangesAsync();
        return payment;
    }
}
