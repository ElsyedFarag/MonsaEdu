using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Helpers;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Auth.Commands.Login;

namespace MonsaEdu.Application.Features.Auth.Commands.VerifyTwoFactor;

// الخطوة الثانية من تسجيل الدخول لحساب محتاج 2FA (راجع LoginCommandHandler) - بيتحقق من كود
// الـ 6 أرقام اللي وصل على البريد، ولو صح بيصدر نفس توكنات الدخول العادية بالظبط (AuthTokenIssuer)
public record VerifyTwoFactorCommand(int UserId, string Code, string? DeviceInfo = null, string? IpAddress = null)
    : IRequest<LoginResult>;

public class VerifyTwoFactorCommandValidator : AbstractValidator<VerifyTwoFactorCommand>
{
    public VerifyTwoFactorCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty();
    }
}

public class VerifyTwoFactorCommandHandler : IRequestHandler<VerifyTwoFactorCommand, LoginResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IJwtService _jwt;
    private readonly IPasswordHasher _hasher;

    public VerifyTwoFactorCommandHandler(IApplicationDbContext db, IJwtService jwt, IPasswordHasher hasher)
    {
        _db = db;
        _jwt = jwt;
        _hasher = hasher;
    }

    public async Task<LoginResult> Handle(VerifyTwoFactorCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

        // نفس رسالة الخطأ العامة المستخدمة في LoginCommandHandler لأي بيانات غلط - منسيبش
        // فرق واضح بين "المستخدم مش موجود" و"الكود غلط" يبقى مصدر تسريب معلومة لمهاجم
        if (user is null)
            throw new UnauthorizedAccessException("بيانات الدخول غير صحيحة.");

        if (!user.IsActive)
            throw new UnauthorizedAccessException("هذا الحساب غير مُفعّل، تواصل مع الدعم الفني.");

        var otp = await OtpVerifier.FindValidAsync(_db, _hasher, request.UserId, TwoFactorChallengeSender.Purpose, request.Code, cancellationToken);

        if (otp is null)
            throw new UnauthorizedAccessException("الكود غير صحيح أو منتهي الصلاحية.");

        otp.IsUsed = true;

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        var permissions = await PermissionResolver.GetPermissionCodesAsync(_db, roles, cancellationToken);
        var (accessToken, refreshToken) = await AuthTokenIssuer.IssueAsync(
            _db, _jwt, user, roles, permissions, request.DeviceInfo, request.IpAddress, cancellationToken);

        return new LoginResult(user.Id, user.FullName, accessToken, refreshToken, roles, false);
    }
}
