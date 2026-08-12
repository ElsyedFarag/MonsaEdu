using MonsaEdu.Application.Features.Auth.Commands.Login;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Entities;
using Xunit;

namespace MonsaEdu.Application.Tests.Auth;

public class LoginCommandHandlerTests
{
    private static User CreateActiveUser(string email, string rawPassword, FakePasswordHasher hasher, bool twoFactorEnabled = false)
    {
        return new User
        {
            FullName = "طالب تجريبي",
            Email = email,
            PasswordHash = hasher.Hash(rawPassword),
            IsActive = true,
            TwoFactorEnabled = twoFactorEnabled,
        };
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsTokensAndDoesNotRequireTwoFactor()
    {
        // Arrange
        using var db = TestDbContextFactory.Create();
        var hasher = new FakePasswordHasher();
        var jwt = new FakeJwtService();
        var dispatcher = new FakeNotificationDispatcher();

        var user = CreateActiveUser("student@monsaedu.com", "P@ssw0rd", hasher);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var handler = new LoginCommandHandler(db, hasher, jwt, dispatcher);
        var command = new LoginCommand("student@monsaedu.com", "P@ssw0rd");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.False(result.RequiresTwoFactor);
        Assert.NotNull(result.AccessToken);
        Assert.NotNull(result.RefreshToken);
        Assert.Equal(user.Id, result.UserId);

        // لازم توكن تحديث واحد اتخزن فعليًا في القاعدة (مش بس اترجع في الرد)
        Assert.Single(db.RefreshTokens);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ThrowsUnauthorizedAndDoesNotIssueTokens()
    {
        using var db = TestDbContextFactory.Create();
        var hasher = new FakePasswordHasher();
        var jwt = new FakeJwtService();
        var dispatcher = new FakeNotificationDispatcher();

        var user = CreateActiveUser("student@monsaedu.com", "P@ssw0rd", hasher);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var handler = new LoginCommandHandler(db, hasher, jwt, dispatcher);
        var command = new LoginCommand("student@monsaedu.com", "WrongPassword");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => handler.Handle(command, CancellationToken.None));
        Assert.Empty(db.RefreshTokens);
    }

    [Fact]
    public async Task Login_WithUnknownIdentifier_ThrowsUnauthorized()
    {
        using var db = TestDbContextFactory.Create();
        var hasher = new FakePasswordHasher();
        var jwt = new FakeJwtService();
        var dispatcher = new FakeNotificationDispatcher();

        var handler = new LoginCommandHandler(db, hasher, jwt, dispatcher);
        var command = new LoginCommand("nobody@monsaedu.com", "P@ssw0rd");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Login_WithInactiveAccount_ThrowsUnauthorized()
    {
        using var db = TestDbContextFactory.Create();
        var hasher = new FakePasswordHasher();
        var jwt = new FakeJwtService();
        var dispatcher = new FakeNotificationDispatcher();

        var user = CreateActiveUser("blocked@monsaedu.com", "P@ssw0rd", hasher);
        user.IsActive = false;
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var handler = new LoginCommandHandler(db, hasher, jwt, dispatcher);
        var command = new LoginCommand("blocked@monsaedu.com", "P@ssw0rd");

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Login_WhenTwoFactorEnabled_ReturnsChallengeWithoutTokensAndSendsEmail()
    {
        using var db = TestDbContextFactory.Create();
        var hasher = new FakePasswordHasher();
        var jwt = new FakeJwtService();
        var dispatcher = new FakeNotificationDispatcher();

        var user = CreateActiveUser("secure@monsaedu.com", "P@ssw0rd", hasher, twoFactorEnabled: true);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var handler = new LoginCommandHandler(db, hasher, jwt, dispatcher);
        var command = new LoginCommand("secure@monsaedu.com", "P@ssw0rd");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.RequiresTwoFactor);
        Assert.Null(result.AccessToken);
        Assert.Null(result.RefreshToken);
        // مفيش أي RefreshToken اتخزن لحد ما يتأكد كود الـ 2FA
        Assert.Empty(db.RefreshTokens);
        // لازم كود اتبعت فعليًا على بريد المستخدم
        Assert.Single(dispatcher.SentEmails);
        Assert.Single(db.OtpCodes);
    }

    [Fact]
    public async Task Login_ByPhoneIdentifier_AlsoWorks()
    {
        using var db = TestDbContextFactory.Create();
        var hasher = new FakePasswordHasher();
        var jwt = new FakeJwtService();
        var dispatcher = new FakeNotificationDispatcher();

        var user = CreateActiveUser("student2@monsaedu.com", "P@ssw0rd", hasher);
        user.Phone = "01012345678";
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var handler = new LoginCommandHandler(db, hasher, jwt, dispatcher);
        var command = new LoginCommand("01012345678", "P@ssw0rd");

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result.AccessToken);
    }
}
