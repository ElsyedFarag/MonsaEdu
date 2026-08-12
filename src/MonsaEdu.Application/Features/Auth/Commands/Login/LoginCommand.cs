using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Helpers;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Commands.Login;

// تسجيل الدخول عبر البريد الإلكتروني أو رقم الهاتف
public record LoginCommand(string Identifier, string Password, string? DeviceInfo = null, string? IpAddress = null)
    : IRequest<LoginResult>;

// AccessToken/RefreshToken بيكونوا null لو RequiresTwoFactor=true (لسه محتاجين كود 2FA لإكمال
// الدخول - راجع VerifyTwoFactorCommand). Roles بترجع في الحالتين، مفيش ضرر من كشفها قبل الـ 2FA
// لأن المستخدم أصلًا أثبت هويته بكلمة المرور الصحيحة في الخطوة دي
public record LoginResult(int UserId, string FullName, string? AccessToken, string? RefreshToken, IList<string> Roles, bool RequiresTwoFactor);

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Identifier).NotEmpty();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtService _jwt;
    private readonly INotificationDispatcher _dispatcher;

    public LoginCommandHandler(IApplicationDbContext db, IPasswordHasher hasher, IJwtService jwt, INotificationDispatcher dispatcher)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
        _dispatcher = dispatcher;
    }

    public async Task<LoginResult> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email == request.Identifier || u.Phone == request.Identifier, cancellationToken);

        if (user is null || user.PasswordHash is null || !_hasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("بيانات الدخول غير صحيحة.");

        if (!user.IsActive)
            throw new UnauthorizedAccessException("هذا الحساب غير مُفعّل، تواصل مع الدعم الفني.");

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();

        // مصادقة ثنائية: بعد التحقق من كلمة المرور بنجاح، لو الحساب محتاج 2FA (حاليًا اختياري
        // لكل الأدوار - بيتطلب بس لو المستخدم فعّله بنفسه، راجع TwoFactorPolicy) منرجعش توكنات
        // خالص لحد ما يتحقق من كود بيوصله على بريده (راجع VerifyTwoFactorCommand لإكمال الخطوة دي)
        if (TwoFactorPolicy.IsRequired(roles, user.TwoFactorEnabled))
        {
            await TwoFactorChallengeSender.SendAsync(_db, _dispatcher, _hasher, user, cancellationToken);
            return new LoginResult(user.Id, user.FullName, null, null, roles, true);
        }

        var permissions = await PermissionResolver.GetPermissionCodesAsync(_db, roles, cancellationToken);
        var (accessToken, refreshToken) = await AuthTokenIssuer.IssueAsync(
            _db, _jwt, user, roles, permissions, request.DeviceInfo, request.IpAddress, cancellationToken);

        return new LoginResult(user.Id, user.FullName, accessToken, refreshToken, roles, false);
    }
}
