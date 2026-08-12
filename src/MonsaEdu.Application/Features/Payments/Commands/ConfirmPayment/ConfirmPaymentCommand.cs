using System.Globalization;
using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Notifications.Commands.SendNotification;
using MonsaEdu.Domain.Constants;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Payments.Commands.ConfirmPayment;

// Webhook تأكيد الدفع من بوابة الدفع (فوري/Paymob/VodafoneCash)
// كل سياق العملية (لأي مادة/باقة/طالب) متخزن على سجل الدفع نفسه من وقت InitiatePayment،
// فمفيش داعي إن استدعاء الـ Webhook يمرر أي بيانات حساسة تانية غير رقم العملية ونتيجتها.
public record ConfirmPaymentCommand(int PaymentId, string TransactionRef, bool Success) : IRequest<Unit>;

public class ConfirmPaymentCommandValidator : AbstractValidator<ConfirmPaymentCommand>
{
    public ConfirmPaymentCommandValidator()
    {
        RuleFor(x => x.TransactionRef).NotEmpty();
    }
}

public class ConfirmPaymentCommandHandler : IRequestHandler<ConfirmPaymentCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly ISender _mediator;
    private readonly IReferralSettingsProvider _referralSettings;

    public ConfirmPaymentCommandHandler(IApplicationDbContext db, ISender mediator, IReferralSettingsProvider referralSettings)
    {
        _db = db;
        _mediator = mediator;
        _referralSettings = referralSettings;
    }

    public async Task<Unit> Handle(ConfirmPaymentCommand request, CancellationToken cancellationToken)
    {
        var payment = await _db.Payments.FirstOrDefaultAsync(p => p.Id == request.PaymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Payment), request.PaymentId);

        if (payment.Status != PaymentStatus.Pending)
            throw new ConflictException("تم معالجة هذه العملية من قبل.");

        payment.TransactionRef = request.TransactionRef;

        if (!request.Success)
        {
            payment.Status = PaymentStatus.Failed;

            // لو الطالب كان استخدم رصيد من محفظة الإحالة في العملية الفاشلة دي، لازم يترجّعله فورًا -
            // العملية اتلغت فعليًا فمفيش سبب يفضل الرصيد محجوز
            if (payment.ReferralCreditUsed > 0)
            {
                var refundStudent = await _db.Students.FirstOrDefaultAsync(s => s.UserId == payment.UserId, cancellationToken);
                if (refundStudent is not null)
                    refundStudent.WalletBalance += payment.ReferralCreditUsed;
            }

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                // نداء تاني للـ webhook بنفس الـ PaymentId وصل بالتوازي وسبقنا بالحفظ - العملية
                // اتعالجت خلاص من النداء التاني، فمفيش داعي نكرر أي حاجة هنا.
                return Unit.Value;
            }
            return Unit.Value;
        }

        if (payment.CourseId is null || payment.PlanId is null)
            throw new ConflictException("عملية الدفع دي مش مرتبطة بمادة أو باقة اشتراك صالحة.");

        var student = await _db.Students.FirstOrDefaultAsync(s => s.UserId == payment.UserId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), payment.UserId);

        payment.Status = PaymentStatus.Success;

        var invoice = new Invoice
        {
            PaymentId = payment.Id,
            InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{payment.Id:D6}"
        };
        _db.Invoices.Add(invoice);

        var plan = await _db.SubscriptionPlans.FindAsync(new object[] { payment.PlanId.Value }, cancellationToken)
            ?? throw new NotFoundException(nameof(SubscriptionPlan), payment.PlanId.Value);

        var startDate = DateTime.UtcNow;
        var subscription = new Subscription
        {
            StudentId = student.Id,
            CourseId = payment.CourseId.Value,
            PlanId = payment.PlanId.Value,
            PaymentId = payment.Id,
            StartDate = startDate,
            EndDate = startDate.AddMonths(plan.DurationMonths),
            Status = SubscriptionStatus.Active
        };
        _db.Subscriptions.Add(subscription);

        if (payment.CouponId.HasValue)
        {
            var coupon = await _db.Coupons.FindAsync(new object[] { payment.CouponId.Value }, cancellationToken);
            if (coupon is not null) coupon.UsedCount += 1;
        }

        // إضافة نصيب المدرس لمحفظته - النسبة قابلة للتعديل من لوحة تحكم الأدمن (تبويب الإعدادات >
        // المدفوعات، راجع UpdatePlatformSettingsCommand)، بنقرأها هنا مباشرة من SystemSettings
        // (مش من نسخة مكاش) عشان نضمن إن حساب المبالغ المالية دايمًا بأحدث قيمة متظبطة، حتى لو
        // الأدمن غيّرها لتوّه ولسه الكاش (لو مفعّل) ماتحدثش
        var course = await _db.Courses.Include(c => c.Teacher).FirstOrDefaultAsync(c => c.Id == payment.CourseId, cancellationToken);
        if (course is not null)
        {
            var revenueShareSetting = await _db.SystemSettings
                .FirstOrDefaultAsync(s => s.Key == PlatformSettingKeys.TeacherRevenueSharePercentage, cancellationToken);
            var teacherRevenueSharePercentage = revenueShareSetting?.Value is not null &&
                decimal.TryParse(revenueShareSetting.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsedShare)
                ? parsedShare
                : PlatformSettingKeys.DefaultTeacherRevenueSharePercentage;

            var teacherShare = payment.Amount * (teacherRevenueSharePercentage / 100m);
            course.Teacher.WalletBalance += teacherShare;
            course.Teacher.TotalEarnings += teacherShare;
            // بنسجّل المبلغ اللي اتضاف بالظبط على الدفعة نفسها - راجع الكومنت على Payment.TeacherRevenueShareAmount
            payment.TeacherRevenueShareAmount = teacherShare;
        }

        // ===== مكافأة الإحالة: لو ده أول اشتراك ناجح للمستخدم ده على الإطلاق، وفيه سجل إحالة
        // Pending بيربطه بطالب تاني قام بدعوته - نكافئ الطالب المُحيل دلوقتي (مش وقت التسجيل) عشان
        // نضمن إن المكافأة مرتبطة باشتراك حقيقي فعلي، مش مجرد تسجيل حساب =====
        int? rewardedReferrerUserId = null;
        decimal rewardAmountGiven = 0;

        var hadEarlierSuccessfulPayment = await _db.Payments.AnyAsync(
            p => p.UserId == payment.UserId && p.Status == PaymentStatus.Success && p.Id != payment.Id, cancellationToken);

        if (!hadEarlierSuccessfulPayment && _referralSettings.Enabled)
        {
            var pendingReferral = await _db.Referrals
                .Include(r => r.ReferrerStudent).ThenInclude(s => s.User)
                .FirstOrDefaultAsync(r => r.ReferredUserId == payment.UserId && r.Status == ReferralStatus.Pending, cancellationToken);

            if (pendingReferral is not null)
            {
                rewardAmountGiven = _referralSettings.ReferrerRewardAmount;
                pendingReferral.Status = ReferralStatus.Rewarded;
                pendingReferral.RewardedAt = DateTime.UtcNow;
                pendingReferral.TriggeringPaymentId = payment.Id;
                pendingReferral.RewardAmount = rewardAmountGiven;
                pendingReferral.ReferrerStudent.WalletBalance += rewardAmountGiven;
                rewardedReferrerUserId = pendingReferral.ReferrerStudent.UserId;
            }
        }

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // نداء تاني بنفس الـ PaymentId (أو نداء بيعدّل رصيد نفس المدرس/نفس الطالب المُحيل) وصل
            // بالتوازي وسبقنا بالحفظ - بما إن فحص Status==Pending حصل قبل ما أي حد يحفظ، أكيد النداء
            // التاني هو اللي فعّل الاشتراك وأضاف الأرباح، فمنكررش نفس العملية تاني.
            throw new ConflictException("تم معالجة هذه العملية من قبل.");
        }

        if (rewardedReferrerUserId.HasValue)
        {
            await _mediator.Send(new SendNotificationCommand(
                new List<int> { rewardedReferrerUserId.Value },
                "مكافأة إحالة جديدة!",
                $"صاحبك اللي دعوته اشترك في المنصة، فتم إضافة {rewardAmountGiven:0.##} جنيه لمحفظتك 🎉",
                NotificationChannel.InApp), cancellationToken);
        }

        return Unit.Value;
    }
}
