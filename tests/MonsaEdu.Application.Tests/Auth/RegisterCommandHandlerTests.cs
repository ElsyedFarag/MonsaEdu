using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Features.Auth.Commands.Register;
using MonsaEdu.Application.Features.Auth.Commands.SendEmailVerification;
using MonsaEdu.Application.Features.Auth.Commands.SendPhoneVerification;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;
using Xunit;

namespace MonsaEdu.Application.Tests.Auth;

public class RegisterCommandHandlerTests
{
    private const int GradeId = 1;

    // كل اختبارات RegisterCommandHandler محتاجة دور "Student" موجود مسبقًا في القاعدة
    // (الـ Handler بيعمل db.Roles.FirstAsync(r => r.Name == "Student") ومبيعملش Fallback)
    private static async Task SeedStudentRoleAsync(MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db)
    {
        db.Roles.Add(new Role { Name = "Student" });
        await db.SaveChangesAsync();
    }

    private static RegisterCommandHandler CreateHandler(
        MonsaEdu.Infrastructure.Persistence.ApplicationDbContext db,
        FakePasswordHasher hasher,
        FakeJwtService jwt,
        FakeSender sender)
        => new(db, hasher, jwt, sender);

    [Fact]
    public async Task Register_WithValidData_CreatesUserStudentAndReturnsTokens()
    {
        using var db = TestDbContextFactory.Create();
        await SeedStudentRoleAsync(db);
        var hasher = new FakePasswordHasher();
        var jwt = new FakeJwtService();
        var sender = new FakeSender();

        var handler = CreateHandler(db, hasher, jwt, sender);
        var command = new RegisterCommand(
            FullName: "طالب جديد", Email: "new@monsaedu.com", Phone: null,
            Password: "P@ssw0rd1", GovernorateId: null, CenterId: null, GradeId: GradeId);

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result.AccessToken);
        Assert.NotNull(result.RefreshToken);
        Assert.False(result.ReferralApplied);

        var createdUser = Assert.Single(db.Users);
        Assert.Equal("new@monsaedu.com", createdUser.Email);
        Assert.Single(createdUser.UserRoles); // اتربط بدور Student تلقائيًا

        var createdStudent = Assert.Single(db.Students);
        Assert.Equal(createdUser.Id, createdStudent.UserId);
        Assert.Equal(GradeId, createdStudent.GradeId);
        Assert.False(string.IsNullOrWhiteSpace(createdStudent.ReferralCode)); // كود إحالة اتولّد تلقائيًا

        // توكن تحديث واحد اتخزن فعليًا
        Assert.Single(db.RefreshTokens);
    }

    [Fact]
    public async Task Register_WithEmail_SendsEmailVerificationCommandThroughMediator()
    {
        using var db = TestDbContextFactory.Create();
        await SeedStudentRoleAsync(db);
        var hasher = new FakePasswordHasher();
        var jwt = new FakeJwtService();
        var sender = new FakeSender();

        var handler = CreateHandler(db, hasher, jwt, sender);
        var command = new RegisterCommand(
            "طالب جديد", "new@monsaedu.com", null, "P@ssw0rd1", null, null, GradeId);

        await handler.Handle(command, CancellationToken.None);

        var sent = Assert.Single(sender.SentRequests);
        Assert.IsType<SendEmailVerificationCommand>(sent);
    }

    [Fact]
    public async Task Register_WithPhoneOnly_SendsPhoneVerificationCommandAndNoEmailCommand()
    {
        using var db = TestDbContextFactory.Create();
        await SeedStudentRoleAsync(db);
        var hasher = new FakePasswordHasher();
        var jwt = new FakeJwtService();
        var sender = new FakeSender();

        var handler = CreateHandler(db, hasher, jwt, sender);
        var command = new RegisterCommand(
            "طالب جديد", null, "01099998888", "P@ssw0rd1", null, null, GradeId);

        await handler.Handle(command, CancellationToken.None);

        var sent = Assert.Single(sender.SentRequests);
        Assert.IsType<SendPhoneVerificationCommand>(sent);
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_ThrowsConflictAndCreatesNothing()
    {
        using var db = TestDbContextFactory.Create();
        await SeedStudentRoleAsync(db);
        var hasher = new FakePasswordHasher();
        var jwt = new FakeJwtService();
        var sender = new FakeSender();

        db.Users.Add(new User { FullName = "مستخدم موجود", Email = "taken@monsaedu.com", PasswordHash = "x" });
        await db.SaveChangesAsync();

        var handler = CreateHandler(db, hasher, jwt, sender);
        var command = new RegisterCommand(
            "طالب جديد", "taken@monsaedu.com", null, "P@ssw0rd1", null, null, GradeId);

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));

        Assert.Single(db.Users); // لسه المستخدم القديم بس
        Assert.Empty(db.Students);
        Assert.Empty(db.RefreshTokens);
    }

    [Fact]
    public async Task Register_WithDuplicatePhone_ThrowsConflict()
    {
        using var db = TestDbContextFactory.Create();
        await SeedStudentRoleAsync(db);
        var hasher = new FakePasswordHasher();
        var jwt = new FakeJwtService();
        var sender = new FakeSender();

        db.Users.Add(new User { FullName = "مستخدم موجود", Phone = "01011112222", PasswordHash = "x" });
        await db.SaveChangesAsync();

        var handler = CreateHandler(db, hasher, jwt, sender);
        var command = new RegisterCommand(
            "طالب جديد", null, "01011112222", "P@ssw0rd1", null, null, GradeId);

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Register_WithValidReferralCode_CreatesPendingReferralAndReturnsApplied()
    {
        using var db = TestDbContextFactory.Create();
        await SeedStudentRoleAsync(db);
        var hasher = new FakePasswordHasher();
        var jwt = new FakeJwtService();
        var sender = new FakeSender();

        var referrerUser = new User { FullName = "طالب محيل", Email = "referrer@monsaedu.com", PasswordHash = "x" };
        db.Users.Add(referrerUser);
        await db.SaveChangesAsync();

        var referrerStudent = new Student { UserId = referrerUser.Id, GradeId = GradeId, ReferralCode = "ABCD1234" };
        db.Students.Add(referrerStudent);
        await db.SaveChangesAsync();

        var handler = CreateHandler(db, hasher, jwt, sender);
        var command = new RegisterCommand(
            "طالب مُحال", "referred@monsaedu.com", null, "P@ssw0rd1", null, null, GradeId,
            ReferralCode: "abcd1234"); // lowercase عمدًا - لازم يتطبّع لـ Upper قبل المقارنة

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.ReferralApplied);
        var referral = Assert.Single(db.Referrals);
        Assert.Equal(referrerStudent.Id, referral.ReferrerStudentId);
        Assert.Equal(result.UserId, referral.ReferredUserId);
        Assert.Equal(ReferralStatus.Pending, referral.Status);
        Assert.Equal("ABCD1234", referral.ReferralCodeUsed);
    }

    [Fact]
    public async Task Register_WithUnknownReferralCode_IgnoredSilentlyAndRegistrationStillSucceeds()
    {
        using var db = TestDbContextFactory.Create();
        await SeedStudentRoleAsync(db);
        var hasher = new FakePasswordHasher();
        var jwt = new FakeJwtService();
        var sender = new FakeSender();

        var handler = CreateHandler(db, hasher, jwt, sender);
        var command = new RegisterCommand(
            "طالب جديد", "new@monsaedu.com", null, "P@ssw0rd1", null, null, GradeId,
            ReferralCode: "NOTREAL1");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.False(result.ReferralApplied);
        Assert.Empty(db.Referrals);
        Assert.NotNull(result.AccessToken);
    }

    [Fact]
    public async Task Register_GeneratesDistinctReferralCodesForDifferentStudents()
    {
        using var db = TestDbContextFactory.Create();
        await SeedStudentRoleAsync(db);
        var hasher = new FakePasswordHasher();
        var jwt = new FakeJwtService();
        var sender = new FakeSender();

        var handler = CreateHandler(db, hasher, jwt, sender);
        await handler.Handle(new RegisterCommand("طالب 1", "s1@monsaedu.com", null, "P@ssw0rd1", null, null, GradeId), CancellationToken.None);
        await handler.Handle(new RegisterCommand("طالب 2", "s2@monsaedu.com", null, "P@ssw0rd1", null, null, GradeId), CancellationToken.None);

        var codes = db.Students.Select(s => s.ReferralCode).ToList();
        Assert.Equal(2, codes.Distinct().Count());
    }
}
