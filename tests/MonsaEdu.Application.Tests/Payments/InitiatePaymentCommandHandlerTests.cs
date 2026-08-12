using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Features.Payments.Commands.ConfirmPayment;
using MonsaEdu.Application.Features.Payments.Commands.InitiatePayment;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Enums;
using Xunit;

namespace MonsaEdu.Application.Tests.Payments;

public class InitiatePaymentCommandHandlerTests
{
    private static InitiatePaymentCommandHandler CreateHandler(
        MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db,
        FakePaymentGatewayClient gateway,
        FakeSender sender,
        FakeReferralSettingsProvider referralSettings)
        => new(db, gateway, sender, referralSettings);

    [Fact]
    public async Task Initiate_ValidCourseNoCoupon_CreatesPendingPaymentAndCallsGateway()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db, coursePrice: 1000m);

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, CouponCode: null);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(1000m, result.OriginalAmount);
        Assert.Equal(0m, result.DiscountAmount);
        Assert.Equal(1000m, result.FinalAmount);
        Assert.NotNull(result.RedirectUrl);

        var payment = Assert.Single(db.Payments);
        Assert.Equal(PaymentStatus.Pending, payment.Status);
        Assert.Single(gateway.CheckoutRequests);
    }

    [Fact]
    public async Task Initiate_UserNotVerifiedAtAll_ThrowsConflict()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(
            db, isEmailVerified: false, isPhoneVerified: false);

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, null);

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Empty(db.Payments);
    }

    [Fact]
    public async Task Initiate_PhoneVerifiedOnly_StillAllowedToInitiate()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(
            db, isEmailVerified: false, isPhoneVerified: true);

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, null);

        var result = await handler.Handle(command, CancellationToken.None);
        Assert.NotNull(result.RedirectUrl);
    }

    [Fact]
    public async Task Initiate_WithAlreadyActiveSubscription_ThrowsConflict()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db);
        db.Subscriptions.Add(new MonsaEdu.Domain.Entities.Subscription
        {
            StudentId = seeded.Student.Id,
            CourseId = seeded.Course.Id,
            PlanId = PaymentFlowTestDataBuilder.PlanId,
            StartDate = DateTime.UtcNow.AddDays(-1),
            EndDate = DateTime.UtcNow.AddDays(29),
            Status = SubscriptionStatus.Active,
        });
        await db.SaveChangesAsync();

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, null);

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Initiate_WithValidPercentageCoupon_AppliesDiscount()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db, coursePrice: 1000m);
        await PaymentFlowTestDataBuilder.SeedCouponAsync(db, code: "SAVE20", discountValue: 20m);

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, "SAVE20");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(200m, result.DiscountAmount); // 20% من 1000
        Assert.Equal(800m, result.FinalAmount);
    }

    [Fact]
    public async Task Initiate_WithExpiredCoupon_ThrowsConflict()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db);
        await PaymentFlowTestDataBuilder.SeedCouponAsync(
            db, code: "OLD10", expiryDate: DateTime.UtcNow.AddDays(-1));

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, "OLD10");

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Initiate_WithCouponUsedByThisUserBefore_ThrowsConflict()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db);
        var coupon = await PaymentFlowTestDataBuilder.SeedCouponAsync(db, code: "REPEAT10");

        db.Payments.Add(new MonsaEdu.Domain.Entities.Payment
        {
            UserId = seeded.User.Id,
            Amount = 500m,
            Method = PaymentMethod.Card,
            Status = PaymentStatus.Success,
            CouponId = coupon.Id,
        });
        await db.SaveChangesAsync();

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, "REPEAT10");

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Initiate_WithCouponAtMaxUsage_ThrowsConflict()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db);
        await PaymentFlowTestDataBuilder.SeedCouponAsync(db, code: "MAXED", maxUsage: 5, usedCount: 5);

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, "MAXED");

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Initiate_WithCouponForDifferentCourse_ThrowsConflict()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db);
        await PaymentFlowTestDataBuilder.SeedCouponAsync(db, code: "OTHERCOURSE", courseId: seeded.Course.Id + 999);

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, "OTHERCOURSE");

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Initiate_UnknownCouponCode_ThrowsNotFound()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db);

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, "NOPE");

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Initiate_WithPendingReferralAndNoCoupon_AppliesAutomaticReferralDiscount()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = true, ReferredDiscountPercentage = 10m };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db, coursePrice: 1000m);
        await PaymentFlowTestDataBuilder.SeedPendingReferralAsync(db, seeded.User.Id);

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, CouponCode: null);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(100m, result.DiscountAmount); // 10% خصم ترحيبي تلقائي
        Assert.Equal(900m, result.FinalAmount);
    }

    [Fact]
    public async Task Initiate_WithPendingReferralButManualCouponApplied_DoesNotStackReferralDiscount()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = true, ReferredDiscountPercentage = 10m };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db, coursePrice: 1000m);
        await PaymentFlowTestDataBuilder.SeedPendingReferralAsync(db, seeded.User.Id);
        await PaymentFlowTestDataBuilder.SeedCouponAsync(db, code: "MANUAL5", discountValue: 5m);

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, "MANUAL5");

        var result = await handler.Handle(command, CancellationToken.None);

        // بس خصم الكوبون (5%) - الخصم التلقائي للإحالة اتلغى لوجود كوبون يدوي
        Assert.Equal(50m, result.DiscountAmount);
        Assert.Equal(950m, result.FinalAmount);
    }

    [Fact]
    public async Task Initiate_WithPendingReferralButUserAlreadyPaidBefore_NoAutomaticDiscount()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = true, ReferredDiscountPercentage = 10m };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db, coursePrice: 1000m);
        await PaymentFlowTestDataBuilder.SeedPendingReferralAsync(db, seeded.User.Id);
        db.Payments.Add(new MonsaEdu.Domain.Entities.Payment
        {
            UserId = seeded.User.Id, Amount = 300m, Method = PaymentMethod.Card, Status = PaymentStatus.Success,
        });
        await db.SaveChangesAsync();

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, CouponCode: null);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(0m, result.DiscountAmount);
        Assert.Equal(1000m, result.FinalAmount);
    }

    [Fact]
    public async Task Initiate_UseWalletCredit_DeductsFromStudentWalletAndReducesFinalAmount()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(
            db, coursePrice: 1000m, studentWalletBalance: 150m);

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, CouponCode: null, UseWalletCredit: true);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(150m, result.ReferralCreditUsed);
        Assert.Equal(850m, result.FinalAmount);

        var updatedStudent = db.Students.Single(s => s.Id == seeded.Student.Id);
        Assert.Equal(0m, updatedStudent.WalletBalance);
    }

    [Fact]
    public async Task Initiate_UseWalletCredit_NeverUsesMoreThanFinalAmount()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        // الرصيد أكبر من قيمة المادة بكتير
        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(
            db, coursePrice: 100m, studentWalletBalance: 500m);

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, CouponCode: null, UseWalletCredit: true);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(100m, result.ReferralCreditUsed); // مش أكتر من قيمة المادة
        Assert.Equal(0m, result.FinalAmount);

        var updatedStudent = db.Students.Single(s => s.Id == seeded.Student.Id);
        Assert.Equal(400m, updatedStudent.WalletBalance); // فضل منه رصيد
    }

    [Fact]
    public async Task Initiate_FinalAmountZeroFromFullCoupon_AutoConfirmsInsteadOfCallingGateway()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db, coursePrice: 500m);
        await PaymentFlowTestDataBuilder.SeedCouponAsync(
            db, code: "FREE100", discountType: DiscountType.Percentage, discountValue: 100m);

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, "FREE100");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(0m, result.FinalAmount);
        Assert.Null(result.RedirectUrl);
        Assert.Empty(gateway.CheckoutRequests); // معملش نداء للبوابة أصلًا

        var confirmSent = Assert.Single(sender.SentRequests);
        Assert.IsType<ConfirmPaymentCommand>(confirmSent);
    }

    [Fact]
    public async Task Initiate_UnknownCourse_ThrowsNotFound()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db);

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            seeded.User.Id, seeded.Student.Id, 999_999, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, null);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Initiate_UnknownUser_ThrowsNotFound()
    {
        using var db = TestDbContextFactory.Create();
        var gateway = new FakePaymentGatewayClient();
        var sender = new FakeSender();
        var referralSettings = new FakeReferralSettingsProvider { Enabled = false };

        var seeded = await PaymentFlowTestDataBuilder.SeedVerifiedUserWithCourseAsync(db);

        var handler = CreateHandler(db, gateway, sender, referralSettings);
        var command = new InitiatePaymentCommand(
            999_999, seeded.Student.Id, seeded.Course.Id, PaymentFlowTestDataBuilder.PlanId,
            PaymentMethod.Card, null);

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(command, CancellationToken.None));
    }
}
