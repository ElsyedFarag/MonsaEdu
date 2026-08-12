using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Payments.Commands.ConfirmPayment;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Payments.Commands.InitiatePayment;

// بداية عملية الدفع: بيحسب السعر بعد الخصم (لو فيه كوبون)، بينشئ سجل دفع Pending،
// وبعدين بيطلب من بوابة الدفع الحقيقية (Paymob) جلسة دفع فعلية ويرجع رابط تحويل المستخدم عليه.
// لو الطريقة مش متكاملة مع البوابة (زي التحويل البنكي اليدوي)، بيرجع من غير رابط والدفع فضل Pending لحد المراجعة اليدوية
public record InitiatePaymentCommand(
    int UserId,
    int StudentId,
    int CourseId,
    int PlanId,
    PaymentMethod Method,
    string? CouponCode,
    bool UseWalletCredit = false
) : IRequest<InitiatePaymentResult>;

public record InitiatePaymentResult(
    int PaymentId,
    decimal OriginalAmount,
    decimal DiscountAmount,
    decimal ReferralCreditUsed,
    decimal FinalAmount,
    string? RedirectUrl);

public class InitiatePaymentCommandValidator : AbstractValidator<InitiatePaymentCommand>
{
    public InitiatePaymentCommandValidator()
    {
        RuleFor(x => x.CourseId).GreaterThan(0);
        RuleFor(x => x.PlanId).GreaterThan(0);
    }
}

public class InitiatePaymentCommandHandler : IRequestHandler<InitiatePaymentCommand, InitiatePaymentResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IPaymentGatewayClient _gateway;
    private readonly ISender _mediator;
    private readonly IReferralSettingsProvider _referralSettings;

    public InitiatePaymentCommandHandler(
        IApplicationDbContext db, IPaymentGatewayClient gateway, ISender mediator, IReferralSettingsProvider referralSettings)
    {
        _db = db;
        _gateway = gateway;
        _mediator = mediator;
        _referralSettings = referralSettings;
    }

    public async Task<InitiatePaymentResult> Handle(InitiatePaymentCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        // لازم يكون فيه قناة تواصل واحدة على الأقل (بريد أو هاتف) متأكّدة قبل السماح بأي عملية دفع فعلية -
        // ده بيمنع حسابات وهمية/مزيفة من الشراء، وبيضمن إن في وسيلة موثوقة للتواصل مع المشترك فعلاً لو احتجنا نبلّغه بحاجة عن اشتراكه
        if (!user.IsEmailVerified && !user.IsPhoneVerified)
            throw new ConflictException("لازم تأكّد بريدك الإلكتروني أو رقم هاتفك الأول قبل ما تقدر تشترك في أي مادة.");

        var course = await _db.Courses.FindAsync(new object[] { request.CourseId }, cancellationToken)
            ?? throw new NotFoundException(nameof(Course), request.CourseId);

        var alreadySubscribed = await _db.Subscriptions.AnyAsync(s =>
            s.StudentId == request.StudentId && s.CourseId == request.CourseId &&
            s.Status == SubscriptionStatus.Active && s.EndDate >= DateTime.UtcNow, cancellationToken);
        if (alreadySubscribed)
            throw new ConflictException("لديك اشتراك فعّال بالفعل في هذه المادة.");

        var originalAmount = course.Price;
        decimal discountAmount = 0;
        Coupon? coupon = null;

        if (!string.IsNullOrWhiteSpace(request.CouponCode))
        {
            coupon = await _db.Coupons.FirstOrDefaultAsync(c => c.Code == request.CouponCode, cancellationToken)
                ?? throw new NotFoundException(nameof(Coupon), request.CouponCode);

            if (!coupon.IsActive || (coupon.ExpiryDate.HasValue && coupon.ExpiryDate < DateTime.UtcNow))
                throw new ConflictException("هذا الكوبون غير صالح أو منتهي الصلاحية.");

            if (coupon.MaxUsage.HasValue && coupon.UsedCount >= coupon.MaxUsage)
                throw new ConflictException("تم استنفاد عدد مرات استخدام هذا الكوبون.");

            // كل كوبون مرة واحدة بس لكل مستخدم (بالإضافة للحد الإجمالي فوق) - بنتأكد إنه معندوش
            // عملية دفع ناجحة سابقة بنفس الكوبون ده. الدفعات الفاشلة/الملغية معندهاش تأثير هنا،
            // فلو حاول واتفشلت العملية يقدر يجرب تاني بنفس الكوبون من غير مشكلة
            var alreadyUsedByUser = await _db.Payments.AnyAsync(p =>
                p.CouponId == coupon.Id && p.UserId == request.UserId && p.Status == PaymentStatus.Success,
                cancellationToken);
            if (alreadyUsedByUser)
                throw new ConflictException("لقد استخدمت هذا الكوبون من قبل.");

            if (coupon.CourseId.HasValue && coupon.CourseId != request.CourseId)
                throw new ConflictException("هذا الكوبون غير صالح لهذه المادة.");

            discountAmount = coupon.DiscountType == DiscountType.Percentage
                ? originalAmount * (coupon.DiscountValue / 100)
                : Math.Min(coupon.DiscountValue, originalAmount);
        }

        var finalAmount = Math.Max(0, originalAmount - discountAmount);

        // ===== خصم الترحيب التلقائي للإحالة (Referral) - بيتفعّل بس لو مفيش كوبون مُدخل يدويًا،
        // النظام مفعّل، الطالب اتسجّل بكود إحالة صحيح (سجل Referral لسه Pending)، ومعندوش أي عملية
        // دفع ناجحة سابقة (يعني ده أول اشتراك فعلي له فعلًا) =====
        decimal referralDiscountAmount = 0;
        if (coupon == null && _referralSettings.Enabled)
        {
            var hasPendingReferral = await _db.Referrals.AnyAsync(
                r => r.ReferredUserId == request.UserId && r.Status == ReferralStatus.Pending, cancellationToken);

            if (hasPendingReferral)
            {
                var hasSuccessfulPaymentBefore = await _db.Payments.AnyAsync(
                    p => p.UserId == request.UserId && p.Status == PaymentStatus.Success, cancellationToken);

                if (!hasSuccessfulPaymentBefore)
                {
                    referralDiscountAmount = finalAmount * (_referralSettings.ReferredDiscountPercentage / 100);
                    finalAmount = Math.Max(0, finalAmount - referralDiscountAmount);
                }
            }
        }

        // ===== استخدام رصيد محفظة الإحالة (Student.WalletBalance) كخصم إضافي - اختياري، بيطلبه
        // الطالب صراحة وقت الدفع. بيتحجز المبلغ من رصيده فورًا؛ لو العملية فشلت أو اتلغت لاحقًا
        // بيترجّع تلقائيًا (راجع ConfirmPaymentCommand و RefundPaymentCommand) =====
        decimal walletCreditUsed = 0;
        if (request.UseWalletCredit && finalAmount > 0)
        {
            var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == request.StudentId, cancellationToken)
                ?? throw new NotFoundException(nameof(Student), request.StudentId);

            walletCreditUsed = Math.Min(student.WalletBalance, finalAmount);
            if (walletCreditUsed > 0)
            {
                student.WalletBalance -= walletCreditUsed;
                finalAmount = Math.Max(0, finalAmount - walletCreditUsed);
            }
        }

        var payment = new Payment
        {
            UserId = request.UserId,
            Amount = finalAmount,
            Method = request.Method,
            Status = PaymentStatus.Pending,
            CouponId = coupon?.Id,
            CourseId = request.CourseId,
            PlanId = request.PlanId,
            ReferralCreditUsed = walletCreditUsed,
            ReferralDiscountAmount = referralDiscountAmount,
        };

        _db.Payments.Add(payment);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // حصل استخدام تاني لنفس رصيد محفظة الطالب في نفس اللحظة (مثلًا فتح المتصفح في تابين
            // وحاول يدفع مرتين) - نرفض الطلب بأمان بدل ما نسمح باستخدام رصيد أكتر من المتاح فعليًا
            throw new ConflictException("حصل تعديل على رصيد محفظتك في نفس اللحظة، من فضلك أعد المحاولة.");
        }

        string? redirectUrl = null;
        if (finalAmount <= 0)
        {
            // كوبون بخصم 100% - مفيش أي مبلغ فعلي يتحصّل، فبنفعّل الاشتراك على طول من غير ما نستدعي بوابة الدفع
            await _mediator.Send(new ConfirmPaymentCommand(payment.Id, "FREE-COUPON", true), cancellationToken);
        }
        else
        {
            var session = await _gateway.CreateCheckoutSessionAsync(
                new PaymentCheckoutRequest(payment.Id, request.Method, finalAmount, user.FullName, user.Email, user.Phone),
                cancellationToken);
            redirectUrl = session?.RedirectUrl;
        }

        return new InitiatePaymentResult(
            payment.Id, originalAmount, discountAmount + referralDiscountAmount, walletCreditUsed, finalAmount, redirectUrl);
    }
}
