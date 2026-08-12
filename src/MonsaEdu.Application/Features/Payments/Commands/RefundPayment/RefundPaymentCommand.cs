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

namespace MonsaEdu.Application.Features.Payments.Commands.RefundPayment;

// استرجاع قيمة عملية دفع ناجحة (Refund) - إجراء إداري بس (PermissionCodes.PaymentsManage).
// بيعمل: تحويل حالة الدفع لـ Refunded، إلغاء الاشتراك المرتبط بيها (لو لسه فعّال) عشان الطالب
// يفقد الوصول للمادة فورًا، واسترجاع نصيب المدرس (اللي اتضاف لمحفظته وقت ConfirmPaymentCommand)
// منها - كل ده جوه معاملة واحدة (SaveChangesAsync واحد) عشان يفضل الوضع متسق دايمًا.
public record RefundPaymentCommand(int PaymentId, int PerformedByAdminId, string Reason) : IRequest<Unit>;

public class RefundPaymentCommandValidator : AbstractValidator<RefundPaymentCommand>
{
    public RefundPaymentCommandValidator()
    {
        RuleFor(x => x.PaymentId).GreaterThan(0);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public class RefundPaymentCommandHandler : IRequestHandler<RefundPaymentCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly ISender _mediator;

    public RefundPaymentCommandHandler(IApplicationDbContext db, ISender mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task<Unit> Handle(RefundPaymentCommand request, CancellationToken cancellationToken)
    {
        var payment = await _db.Payments
            .Include(p => p.User)
            .Include(p => p.Course).ThenInclude(c => c!.Teacher)
            .FirstOrDefaultAsync(p => p.Id == request.PaymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Payment), request.PaymentId);

        if (payment.Status != PaymentStatus.Success)
            throw new ConflictException("لا يمكن استرجاع عملية دفع لم تكتمل بنجاح أو مسترجعة بالفعل.");

        payment.Status = PaymentStatus.Refunded;
        payment.RefundedAt = DateTime.UtcNow;
        payment.RefundReason = request.Reason;

        // إلغاء الاشتراك المرتبط بالدفعة دي (لو لسه فعّال) - الطالب بيفقد الوصول للمادة فورًا.
        // ملحوظة: مفيش Cascade تلقائي هنا لأي بيانات إنجاز سابقة (تقدم دروس، محاولات امتحانات..) -
        // دي بتفضل موجودة تاريخيًا حتى لو الاشتراك اتلغى، وده سلوك مقصود مش نقص
        var subscription = await _db.Subscriptions
            .FirstOrDefaultAsync(s => s.PaymentId == payment.Id, cancellationToken);
        if (subscription is not null && subscription.Status == SubscriptionStatus.Active)
            subscription.Status = SubscriptionStatus.Cancelled;

        // استرجاع نصيب المدرس من محفظته. بنستخدم المبلغ المسجّل فعليًا على الدفعة نفسها
        // (Payment.TeacherRevenueShareAmount) بدل ما نعيد حسابه بالنسبة الحالية من الإعدادات -
        // عشان لو الأدمن غيّر نسبة أتعاب المدرس بعد تاريخ الدفعة دي، الاسترجاع يفضل يعكس بالظبط
        // نفس المبلغ اللي كان اتضاف وقتها. الـ fallback هنا (إعادة الحساب بالنسبة الحالية) بس
        // للدفعات القديمة اللي اتعملت قبل إضافة العمود ده ومفيش عندها قيمة مسجّلة.
        // ⚠️ لو المدرس كان سحب المبلغ ده بالفعل (WithdrawRequest منفّذ)، الرصيد ممكن يبقى سالب
        // هنا - ده تصرّف مقصود (بيوضّح للإدارة إن فيه مديونية على المدرس) بدل ما نمنع الاسترجاع
        // أو نسمح بمحفظة "مجانية" غير متسقة مع الفلوس الفعلية.
        if (payment.Course?.Teacher is { } teacher)
        {
            decimal teacherShare;
            if (payment.TeacherRevenueShareAmount is { } recordedShare)
            {
                teacherShare = recordedShare;
            }
            else
            {
                var revenueShareSetting = await _db.SystemSettings
                    .FirstOrDefaultAsync(s => s.Key == PlatformSettingKeys.TeacherRevenueSharePercentage, cancellationToken);
                var teacherRevenueSharePercentage = revenueShareSetting?.Value is not null &&
                    decimal.TryParse(revenueShareSetting.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsedShare)
                    ? parsedShare
                    : PlatformSettingKeys.DefaultTeacherRevenueSharePercentage;
                teacherShare = payment.Amount * (teacherRevenueSharePercentage / 100m);
            }

            teacher.WalletBalance -= teacherShare;
            teacher.TotalEarnings -= teacherShare;
        }

        // استرجاع رصيد محفظة الإحالة اللي كان الطالب استخدمه في الدفعة دي (لو استخدم) - العملية
        // اتلغت، فمفيش سبب يفضل الرصيد ده محجوز/مستهلك
        if (payment.ReferralCreditUsed > 0)
        {
            var payingStudent = await _db.Students.FirstOrDefaultAsync(s => s.UserId == payment.UserId, cancellationToken);
            if (payingStudent is not null)
                payingStudent.WalletBalance += payment.ReferralCreditUsed;
        }

        // ⚠️ لو الدفعة دي هي بالظبط اللي كانت كافأت طالب تاني (المُحيل) وقت ConfirmPaymentCommand،
        // لازم نعكس المكافأة: نرجّع سجل الإحالة لـ Pending (يقدر يتكافأ تاني لو الطالب اشترك فعليًا
        // مرة تانية لاحقًا) ونسحب المبلغ من محفظة المُحيل. نفس ملاحظة "الرصيد ممكن يبقى سالب" فوق
        // بتنطبق هنا كمان لو المُحيل كان سحب المبلغ ده بالفعل.
        var triggeredReferral = await _db.Referrals
            .Include(r => r.ReferrerStudent)
            .FirstOrDefaultAsync(r => r.TriggeringPaymentId == payment.Id && r.Status == ReferralStatus.Rewarded, cancellationToken);
        if (triggeredReferral is not null)
        {
            triggeredReferral.ReferrerStudent.WalletBalance -= triggeredReferral.RewardAmount ?? 0;
            triggeredReferral.Status = ReferralStatus.Pending;
            triggeredReferral.RewardedAt = null;
            triggeredReferral.TriggeringPaymentId = null;
            triggeredReferral.RewardAmount = null;
        }

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = request.PerformedByAdminId,
            Action = "RefundPayment",
            EntityName = nameof(Payment),
            EntityId = payment.Id,
            NewValue = request.Reason
        });

        await _db.SaveChangesAsync(cancellationToken);

        await _mediator.Send(new SendNotificationCommand(
            new List<int> { payment.UserId },
            "تم استرجاع قيمة عملية الدفع",
            $"تم استرجاع مبلغ {payment.Amount:0.##} جنيه من عملية الدفع رقم {payment.Id}. السبب: {request.Reason}",
            NotificationChannel.Email), cancellationToken);

        return Unit.Value;
    }
}
