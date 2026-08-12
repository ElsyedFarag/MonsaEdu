using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Features.Payments.Commands.RefundPayment;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Enums;
using Xunit;

namespace MonsaEdu.Application.Tests.Payments;

public class RefundPaymentCommandHandlerTests
{
    private const int AdminId = 1;
    private const string Reason = "طلب الطالب استرجاع المبلغ";

    [Fact]
    public async Task Refund_SuccessfulPayment_MarksPaymentRefundedAndDeductsTeacherShare()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var seeded = await PaymentTestDataBuilder.SeedSuccessfulPaymentAsync(db, amount: 1000m, teacherInitialWallet: 5000m);

        var handler = new RefundPaymentCommandHandler(db, sender);
        await handler.Handle(new RefundPaymentCommand(seeded.Payment.Id, AdminId, Reason), CancellationToken.None);

        var updatedPayment = db.Payments.Single(p => p.Id == seeded.Payment.Id);
        Assert.Equal(PaymentStatus.Refunded, updatedPayment.Status);
        Assert.NotNull(updatedPayment.RefundedAt);
        Assert.Equal(Reason, updatedPayment.RefundReason);

        // نصيب المدرس 70% من 1000 = 700 - المفروض ينخصم من محفظته وأرباحه الكلية
        var updatedTeacher = db.Teachers.Single(t => t.Id == seeded.Teacher.Id);
        Assert.Equal(5000m - 700m, updatedTeacher.WalletBalance);
        Assert.Equal(5000m - 700m, updatedTeacher.TotalEarnings);
    }

    [Fact]
    public async Task Refund_TeacherAlreadyWithdrewShare_AllowsWalletToGoNegative()
    {
        // ⚠️ سلوك مقصود موثّق في الكود نفسه: لو المدرس سحب نصيبه قبل الاسترجاع، رصيد محفظته
        // ممكن يبقى بالسالب (مديونية) بدل ما نمنع الاسترجاع خالص
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var seeded = await PaymentTestDataBuilder.SeedSuccessfulPaymentAsync(db, amount: 1000m, teacherInitialWallet: 200m);

        var handler = new RefundPaymentCommandHandler(db, sender);
        await handler.Handle(new RefundPaymentCommand(seeded.Payment.Id, AdminId, Reason), CancellationToken.None);

        var updatedTeacher = db.Teachers.Single(t => t.Id == seeded.Teacher.Id);
        Assert.Equal(200m - 700m, updatedTeacher.WalletBalance); // -500
    }

    [Fact]
    public async Task Refund_WithActiveSubscription_CancelsSubscriptionImmediately()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var seeded = await PaymentTestDataBuilder.SeedSuccessfulPaymentAsync(db, withActiveSubscription: true);

        var handler = new RefundPaymentCommandHandler(db, sender);
        await handler.Handle(new RefundPaymentCommand(seeded.Payment.Id, AdminId, Reason), CancellationToken.None);

        var updatedSubscription = db.Subscriptions.Single(s => s.Id == seeded.Subscription!.Id);
        Assert.Equal(SubscriptionStatus.Cancelled, updatedSubscription.Status);
    }

    [Fact]
    public async Task Refund_WithReferralCreditUsedInOriginalPayment_RefundsCreditToStudentWallet()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var seeded = await PaymentTestDataBuilder.SeedSuccessfulPaymentAsync(db, referralCreditUsed: 30m);

        var handler = new RefundPaymentCommandHandler(db, sender);
        await handler.Handle(new RefundPaymentCommand(seeded.Payment.Id, AdminId, Reason), CancellationToken.None);

        var updatedStudent = db.Students.Single(s => s.Id == seeded.Student!.Id);
        Assert.Equal(30m, updatedStudent.WalletBalance);
    }

    [Fact]
    public async Task Refund_WhenPaymentTriggeredAReward_ReversesReferralAndDeductsReferrerWallet()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var seeded = await PaymentTestDataBuilder.SeedSuccessfulPaymentAsync(db);
        var referral = await PaymentTestDataBuilder.SeedRewardedReferralAsync(db, seeded.Payment.Id, rewardAmount: 50m);

        var handler = new RefundPaymentCommandHandler(db, sender);
        await handler.Handle(new RefundPaymentCommand(seeded.Payment.Id, AdminId, Reason), CancellationToken.None);

        var updatedReferral = db.Referrals.Single(r => r.Id == referral.Id);
        Assert.Equal(ReferralStatus.Pending, updatedReferral.Status);
        Assert.Null(updatedReferral.RewardedAt);
        Assert.Null(updatedReferral.TriggeringPaymentId);
        Assert.Null(updatedReferral.RewardAmount);

        var updatedReferrer = db.Students.Single(s => s.Id == referral.ReferrerStudentId);
        Assert.Equal(0m, updatedReferrer.WalletBalance); // كان معاه 50 (المكافأة) وترجعت
    }

    [Fact]
    public async Task Refund_AlreadyRefundedPayment_ThrowsConflictException()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var seeded = await PaymentTestDataBuilder.SeedSuccessfulPaymentAsync(db);
        seeded.Payment.Status = PaymentStatus.Refunded;
        await db.SaveChangesAsync();

        var handler = new RefundPaymentCommandHandler(db, sender);

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(new RefundPaymentCommand(seeded.Payment.Id, AdminId, Reason), CancellationToken.None));
    }

    [Fact]
    public async Task Refund_PendingPayment_ThrowsConflictException()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var seeded = await PaymentTestDataBuilder.SeedSuccessfulPaymentAsync(db);
        seeded.Payment.Status = PaymentStatus.Pending;
        await db.SaveChangesAsync();

        var handler = new RefundPaymentCommandHandler(db, sender);

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(new RefundPaymentCommand(seeded.Payment.Id, AdminId, Reason), CancellationToken.None));
    }

    [Fact]
    public async Task Refund_UnknownPaymentId_ThrowsNotFoundException()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var handler = new RefundPaymentCommandHandler(db, sender);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new RefundPaymentCommand(999_999, AdminId, Reason), CancellationToken.None));
    }

    [Fact]
    public async Task Refund_WritesAuditLogAndNotifiesThePayer()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var seeded = await PaymentTestDataBuilder.SeedSuccessfulPaymentAsync(db);

        var handler = new RefundPaymentCommandHandler(db, sender);
        await handler.Handle(new RefundPaymentCommand(seeded.Payment.Id, AdminId, Reason), CancellationToken.None);

        var auditLog = Assert.Single(db.AuditLogs);
        Assert.Equal("RefundPayment", auditLog.Action);
        Assert.Equal(AdminId, auditLog.UserId);
        Assert.Equal(Reason, auditLog.NewValue);

        // لازم أمر إرسال إشعار واحد بس اتبعت عن طريق الـ ISender لصاحب الدفعة
        Assert.Single(sender.SentRequests);
    }
}
