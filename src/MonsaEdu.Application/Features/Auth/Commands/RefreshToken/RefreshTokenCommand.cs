using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Helpers;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Commands.RefreshToken;

public record RefreshTokenCommand(string RefreshToken, string? DeviceInfo = null, string? IpAddress = null) : IRequest<RefreshTokenResult>;

public record RefreshTokenResult(string AccessToken, string RefreshToken);

public class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, RefreshTokenResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IJwtService _jwt;

    public RefreshTokenCommandHandler(IApplicationDbContext db, IJwtService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    public async Task<RefreshTokenResult> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var hashedIncoming = _jwt.HashRefreshToken(request.RefreshToken);

        var token = await _db.RefreshTokens
            .Include(t => t.User).ThenInclude(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(t => t.Token == hashedIncoming, cancellationToken);

        if (token is null || token.IsRevoked || token.ExpiresAt < DateTime.UtcNow)
            throw new UnauthorizedAccessException("رمز التحديث غير صالح أو منتهي الصلاحية.");

        token.IsRevoked = true;

        if (!token.User.IsActive)
        {
            // لازم نمنع تجديد التوكن لحساب اتعطّل بعد ما بدأ جلسته - وإلا حظر الإدارة لمستخدم
            // شغال بالفعل مبيبقاش له أي أثر عملي لحد ما الـ access token القديم ينتهي، وحتى
            // وقتها كان هيقدر يجدد نفسه تلقائيًا (silent refresh) من غير أي انقطاع فعلي.
            await _db.SaveChangesAsync(cancellationToken); // نحفظ إبطال التوكن الحالي قبل الرفض
            throw new UnauthorizedAccessException("هذا الحساب غير مُفعّل، تواصل مع الدعم الفني.");
        }

        var roles = token.User.UserRoles.Select(ur => ur.Role.Name).ToList();
        var permissions = await PermissionResolver.GetPermissionCodesAsync(_db, roles, cancellationToken);
        var newAccessToken = _jwt.GenerateAccessToken(token.User, roles, permissions);
        var newRefreshToken = _jwt.GenerateRefreshToken();

        _db.RefreshTokens.Add(RefreshTokenFactory.Create(
            token.UserId, newRefreshToken, _jwt, token.SessionId, request.DeviceInfo ?? token.DeviceInfo, request.IpAddress ?? token.IpAddress));

        await _db.SaveChangesAsync(cancellationToken);

        return new RefreshTokenResult(newAccessToken, newRefreshToken);
    }
}
