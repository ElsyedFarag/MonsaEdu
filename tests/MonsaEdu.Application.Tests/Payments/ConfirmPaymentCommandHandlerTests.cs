using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Features.Notifications.Commands.SendNotification;
using MonsaEdu.Application.Features.Payments.Commands.ConfirmPayment;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Enums;
using Xunit;

namespace MonsaEdu.Application.Tests.Payments;

public class ConfirmPaymentCommandHandlerTests
{
    private static ConfirmPaymentCommandHandler CreateHandler(
        MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db,
        FakeSender sender,
        FakeReferralSettingsProvider referralSettings)
        => new(db, sender, referralSettings);

    [Fact]
    public async Task Confirm_SuccessfulPayment_ActivatesSubscriptionCreatesInvoiceAndPaysTeacherShare()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db, coursePrice: 1000m);
        var payment = await PaymentFlowTestDataBuilder.SeedPendingPaymentAsync(
            db, seeded.User.Id, seeded.Course.Id, amount: 1000m);

        var handler = CreateHandler(db, sender, referralSettings);
        await handler.Handle(new ConfirmPaymentCommand(payment.Id, "TXN-1", true), CancellationToken.None);

        var updatedPayment = db.Payments.Single(p => p.Id == payment.Id);
        Assert.Equal(PaymentStatus.Success, updatedPayment.Status);
        Assert.Equal("TXN-1", updatedPayment.TransactionRef);

        var subscription = Assert.Single(db.Subscriptions);
        Assert.Equal(seeded.Student.Id, subscription.StudentId);
        Assert.Equal(seeded.Course.Id, subscription.CourseId);
        Assert.Equal(SubscriptionStatus.Active, subscription.Status);
        Assert.Equal(subscription.StartDate.AddMonths(PaymentFlowTestDataBuilder.PlanDurationMonths), subscription.EndDate);

        Assert.Single(db.Invoices);

        // نصيب المدرس 70% من 1000 = 700
        var updatedTeacher = db.Teachers.Single(t => t.Id == seeded.Teacher.Id);
        Assert.Equal(700m, updatedTeacher.WalletBalance);
        Assert.Equal(700m, updatedTeacher.TotalEarnings);
    }

    [Fact]
    public async Task Confirm_FailedPayment_MarksFailedAndDoesNotCreateSubscription()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db);
        var payment = await PaymentFlowTestDataBuilder.SeedPendingPaymentAsync(db, seeded.User.Id, seeded.Course.Id);

        var handler = CreateHandler(db, sender, referralSettings);
        await handler.Handle(new ConfirmPaymentCommand(payment.Id, "TXN-FAIL", false), CancellationToken.None);

        var updatedPayment = db.Payments.Single(p => p.Id == payment.Id);
        Assert.Equal(PaymentStatus.Failed, updatedPayment.Status);
        Assert.Empty(db.Subscriptions);
    }

    [Fact]
    public async Task Confirm_FailedPaymentThatUsedWalletCredit_RefundsCreditToStudentWallet()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db, studentWalletBalance: 0m);
        var payment = await PaymentFlowTestDataBuilder.SeedPendingPaymentAsync(
            db, seeded.User.Id, seeded.Course.Id, referralCreditUsed: 75m);

        var handler = CreateHandler(db, sender, referralSettings);
        await handler.Handle(new ConfirmPaymentCommand(payment.Id, "TXN-FAIL", false), CancellationToken.None);

        var updatedStudent = db.Students.Single(s => s.Id == seeded.Student.Id);
        Assert.Equal(75m, updatedStudent.WalletBalance);
    }

    [Fact]
    public async Task Confirm_SuccessfulPaymentWithCoupon_IncrementsCouponUsedCount()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db);
        var coupon = await PaymentFlowTestDataBuilder.SeedCouponAsync(db, code: "USEDONCE", usedCount: 3);
        var payment = await PaymentFlowTestDataBuilder.SeedPendingPaymentAsync(
            db, seeded.User.Id, seeded.Course.Id, couponId: coupon.Id);

        var handler = CreateHandler(db, sender, referralSettings);
        await handler.Handle(new ConfirmPaymentCommand(payment.Id, "TXN-2", true), CancellationToken.None);

        var updatedCoupon = db.Coupons.Single(c => c.Id == coupon.Id);
        Assert.Equal(4, updatedCoupon.UsedCount);
    }

    [Fact]
    public async Task Confirm_FirstSuccessfulPaymentWithPendingReferral_RewardsReferrerAndNotifiesThem()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = true, ReferrerRewardAmount = 50m };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db);
        var referral = await PaymentFlowTestDataBuilder.SeedPendingReferralAsync(db, seeded.User.Id);
        var payment = await PaymentFlowTestDataBuilder.SeedPendingPaymentAsync(db, seeded.User.Id, seeded.Course.Id);

        var handler = CreateHandler(db, sender, referralSettings);
        await handler.Handle(new ConfirmPaymentCommand(payment.Id, "TXN-3", true), CancellationToken.None);

        var updatedReferral = db.Referrals.Single(r => r.Id == referral.Id);
        Assert.Equal(ReferralStatus.Rewarded, updatedReferral.Status);
        Assert.Equal(payment.Id, updatedReferral.TriggeringPaymentId);
        Assert.Equal(50m, updatedReferral.RewardAmount);
        Assert.NotNull(updatedReferral.RewardedAt);

        var updatedReferrer = db.Students.Single(s => s.Id == referral.ReferrerStudentId);
        Assert.Equal(50m, updatedReferrer.WalletBalance);

        // إشعار واحد اتبعت للمُحيل عن طريق ISender
        var sentNotification = Assert.Single(sender.SentRequests);
        Assert.IsType<SendNotificationCommand>(sentNotification);
    }

    [Fact]
    public async Task Confirm_UserAlreadyHadASuccessfulPaymentBefore_DoesNotRewardReferralAgain()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = true, ReferrerRewardAmount = 50m };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db);
        var referral = await PaymentFlowTestDataBuilder.SeedPendingReferralAsync(db, seeded.User.Id);

        // دفعة ناجحة سابقة (مش أول مرة للمستخدم ده)
        db.Payments.Add(new MonsaEdu.Domain.Entities.Payment
        {
            UserId = seeded.User.Id, Amount = 200m, Method = PaymentMethod.Card, Status = PaymentStatus.Success,
        });
        await db.SaveChangesAsync();

        var payment = await PaymentFlowTestDataBuilder.SeedPendingPaymentAsync(db, seeded.User.Id, seeded.Course.Id);

        var handler = CreateHandler(db, sender, referralSettings);
        await handler.Handle(new ConfirmPaymentCommand(payment.Id, "TXN-4", true), CancellationToken.None);

        var updatedReferral = db.Referrals.Single(r => r.Id == referral.Id);
        Assert.Equal(ReferralStatus.Pending, updatedReferral.Status); // فضلت من غير مكافأة
        Assert.Empty(sender.SentRequests); // ولا إشعار اتبعت
    }

    [Fact]
    public async Task Confirm_ReferralSystemDisabled_DoesNotRewardEvenWithPendingReferral()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db);
        var referral = await PaymentFlowTestDataBuilder.SeedPendingReferralAsync(db, seeded.User.Id);
        var payment = await PaymentFlowTestDataBuilder.SeedPendingPaymentAsync(db, seeded.User.Id, seeded.Course.Id);

        var handler = CreateHandler(db, sender, referralSettings);
        await handler.Handle(new ConfirmPaymentCommand(payment.Id, "TXN-5", true), CancellationToken.None);

        var updatedReferral = db.Referrals.Single(r => r.Id == referral.Id);
        Assert.Equal(ReferralStatus.Pending, updatedReferral.Status);
    }

    [Fact]
    public async Task Confirm_AlreadyProcessedPayment_ThrowsConflict()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db);
        var payment = await PaymentFlowTestDataBuilder.SeedPendingPaymentAsync(db, seeded.User.Id, seeded.Course.Id);
        payment.Status = PaymentStatus.Success;
        await db.SaveChangesAsync();

        var handler = CreateHandler(db, sender, referralSettings);

        await Assert.ThrowsAsync<ConflictException>(
            () => handler.Handle(new ConfirmPaymentCommand(payment.Id, "TXN-6", true), CancellationToken.None));
    }

    [Fact]
    public async Task Confirm_UnknownPaymentId_ThrowsNotFound()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };
        var handler = CreateHandler(db, sender, referralSettings);

        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.Handle(new ConfirmPaymentCommand(999_999, "TXN-7", true), CancellationToken.None));
    }

    [Fact]
    public async Task Confirm_PaymentWithoutCourseOrPlan_ThrowsConflict()
    {
        using var db = TestDbContextFactory.Create();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var payment = new MonsaEdu.Domain.Entities.Payment
        {
            UserId = 1, Amount = 100m, Method = PaymentMethod.Card, Status = PaymentStatus.Pending,
        };
        db.Payments.Add(payment);
        await db.SaveChangesAsync();

        var handler = CreateHandler(db, sender, referralSettings);

        await Assert.ThrowsAsync<ConflictException>(
            () => handler.Handle(new ConfirmPaymentCommand(payment.Id, "TXN-8", true), CancellationToken.None));
    }
}
