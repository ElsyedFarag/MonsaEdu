using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Common.Helpers;

// إصدار توكن الدخول + توكن التحديث بشكل موحّد - نفس المنطق اللي كان مكرر في LoginCommandHandler
// وبقى محتاج يتكرر تاني في VerifyTwoFactorCommandHandler (خطوة إكمال الدخول بعد نجاح كود الـ 2FA)،
// فسحبناه هنا مرة واحدة زي RefreshTokenFactory بالظبط
public static class AuthTokenIssuer
{
    public static async Task<(string AccessToken, string RefreshToken)> IssueAsync(
        IApplicationDbContext db,
        IJwtService jwt,
        User user,
        IList<string> roles,
        IList<string> permissions,
        string? deviceInfo,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var accessToken = jwt.GenerateAccessToken(user, roles, permissions);
        var refreshToken = jwt.GenerateRefreshToken();

        db.RefreshTokens.Add(RefreshTokenFactory.Create(user.Id, refreshToken, jwt, Guid.NewGuid(), deviceInfo, ipAddress));
        await db.SaveChangesAsync(cancellationToken);

        return (accessToken, refreshToken);
    }
}
