using MonsaEdu.Application.Common.Helpers;
using MonsaEdu.Application.Features.Auth.Commands.RefreshToken;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Entities;
using Xunit;

namespace MonsaEdu.Application.Tests.Auth;

public class RefreshTokenCommandHandlerTests
{
    private static User CreateActiveUser(bool isActive = true)
        => new()
        {
            FullName = "طالب تجريبي",
            Email = "student@monsaedu.com",
            PasswordHash = "hashed:P@ssw0rd",
            IsActive = isActive,
        };

    [Fact]
    public async Task Refresh_WithValidToken_ReturnsNewTokensAndRevokesTheOldOne()
    {
        using var db = TestDbContextFactory.Create();
        var jwt = new FakeJwtService();

        var user = CreateActiveUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        const string rawToken = "raw-refresh-token-1";
        var sessionId = Guid.NewGuid();
        var oldToken = RefreshTokenFactory.Create(user.Id, rawToken, jwt, sessionId, "Chrome/Windows", "1.2.3.4");
        db.RefreshTokens.Add(oldToken);
        await db.SaveChangesAsync();

        var handler = new RefreshTokenCommandHandler(db, jwt);
        var result = await handler.Handle(new RefreshTokenCommand(rawToken), CancellationToken.None);

        Assert.NotNull(result.AccessToken);
        Assert.NotNull(result.RefreshToken);
        Assert.NotEqual(rawToken, result.RefreshToken); // توكن جديد فعليًا، مش نفس القديم

        var storedOldToken = db.RefreshTokens.Single(t => t.Id == oldToken.Id);
        Assert.True(storedOldToken.IsRevoked);

        // لازم صف توكن جديد اتضاف (بالإضافة للقديم اللي اتبطّل)
        Assert.Equal(2, db.RefreshTokens.Count());
    }

    [Fact]
    public async Task Refresh_PreservesSameSessionIdAcrossRotation()
    {
        using var db = TestDbContextFactory.Create();
        var jwt = new FakeJwtService();

        var user = CreateActiveUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        const string rawToken = "raw-refresh-token-1";
        var sessionId = Guid.NewGuid();
        db.RefreshTokens.Add(RefreshTokenFactory.Create(user.Id, rawToken, jwt, sessionId, null, null));
        await db.SaveChangesAsync();

        var handler = new RefreshTokenCommandHandler(db, jwt);
        await handler.Handle(new RefreshTokenCommand(rawToken), CancellationToken.None);

        var newToken = db.RefreshTokens.Single(t => !t.IsRevoked);
        Assert.Equal(sessionId, newToken.SessionId);
    }

    [Fact]
    public async Task Refresh_WithUnknownToken_ThrowsUnauthorized()
    {
        using var db = TestDbContextFactory.Create();
        var jwt = new FakeJwtService();
        var handler = new RefreshTokenCommandHandler(db, jwt);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.Handle(new RefreshTokenCommand("no-such-token"), CancellationToken.None));
    }

    [Fact]
    public async Task Refresh_WithAlreadyRevokedToken_ThrowsUnauthorized()
    {
        using var db = TestDbContextFactory.Create();
        var jwt = new FakeJwtService();

        var user = CreateActiveUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        const string rawToken = "raw-refresh-token-1";
        var token = RefreshTokenFactory.Create(user.Id, rawToken, jwt, Guid.NewGuid(), null, null);
        token.IsRevoked = true;
        db.RefreshTokens.Add(token);
        await db.SaveChangesAsync();

        var handler = new RefreshTokenCommandHandler(db, jwt);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.Handle(new RefreshTokenCommand(rawToken), CancellationToken.None));
    }

    [Fact]
    public async Task Refresh_WithExpiredToken_ThrowsUnauthorized()
    {
        using var db = TestDbContextFactory.Create();
        var jwt = new FakeJwtService();

        var user = CreateActiveUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        const string rawToken = "raw-refresh-token-1";
        var token = RefreshTokenFactory.Create(user.Id, rawToken, jwt, Guid.NewGuid(), null, null);
        token.ExpiresAt = DateTime.UtcNow.AddDays(-1);
        db.RefreshTokens.Add(token);
        await db.SaveChangesAsync();

        var handler = new RefreshTokenCommandHandler(db, jwt);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.Handle(new RefreshTokenCommand(rawToken), CancellationToken.None));
    }

    [Fact]
    public async Task Refresh_ForDeactivatedAccount_RevokesOldTokenButThrowsUnauthorizedAndIssuesNoNewToken()
    {
        using var db = TestDbContextFactory.Create();
        var jwt = new FakeJwtService();

        var user = CreateActiveUser(isActive: false);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        const string rawToken = "raw-refresh-token-1";
        var oldToken = RefreshTokenFactory.Create(user.Id, rawToken, jwt, Guid.NewGuid(), null, null);
        db.RefreshTokens.Add(oldToken);
        await db.SaveChangesAsync();

        var handler = new RefreshTokenCommandHandler(db, jwt);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.Handle(new RefreshTokenCommand(rawToken), CancellationToken.None));

        // القرار موثّق في الكود: التوكن القديم لازم يتبطّل حتى لو الحساب معطّل (منع أي استخدام لاحق له)،
        // لكن مفيش توكن جديد اتضاف طالما الحساب معطّل
        var storedOldToken = db.RefreshTokens.Single(t => t.Id == oldToken.Id);
        Assert.True(storedOldToken.IsRevoked);
        Assert.Single(db.RefreshTokens);
    }

    [Fact]
    public async Task Refresh_WithoutExplicitDeviceInfo_KeepsTheOldTokensDeviceInfo()
    {
        using var db = TestDbContextFactory.Create();
        var jwt = new FakeJwtService();

        var user = CreateActiveUser();
        db.Users.Add(user);
        await db.SaveChangesAsync();

        const string rawToken = "raw-refresh-token-1";
        db.RefreshTokens.Add(RefreshTokenFactory.Create(user.Id, rawToken, jwt, Guid.NewGuid(), "Safari/iOS", "9.9.9.9"));
        await db.SaveChangesAsync();

        var handler = new RefreshTokenCommandHandler(db, jwt);
        await handler.Handle(new RefreshTokenCommand(rawToken), CancellationToken.None);

        var newToken = db.RefreshTokens.Single(t => !t.IsRevoked);
        Assert.Equal("Safari/iOS", newToken.DeviceInfo);
        Assert.Equal("9.9.9.9", newToken.IpAddress);
    }
}
