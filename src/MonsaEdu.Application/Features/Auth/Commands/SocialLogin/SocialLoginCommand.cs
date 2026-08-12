using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Helpers;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Auth.Commands.SocialLogin;

// تسجيل الدخول/التسجيل عن طريق Google أو Facebook - بيتحقق من الرمز عند المزوّد نفسه (مش بيوثق بأي بيانات
// جاية من العميل مباشرة). لو المستخدم موجود بالفعل بنفس الإيميل، بيتم تسجيل الدخول مباشرة.
// لو مستخدم جديد ومحتاج بيانات إضافية إلزامية (المرحلة الدراسية) لسه ما اتبعتتش، بنرجع NeedsProfileCompletion=true
// من غير ما ننشئ أي حساب، والفرونت اند يطلب البيانات دي ويعيد نفس الطلب تاني مع تعبئتها
public record SocialLoginCommand(
    string Provider,
    string Token,
    int? GradeId,
    int? GovernorateId,
    int? CenterId,
    string? DeviceInfo = null,
    string? IpAddress = null
) : IRequest<SocialLoginResult>;

public record SocialLoginResult(
    bool NeedsProfileCompletion,
    string? SuggestedFullName,
    int? UserId,
    string? FullName,
    string? AccessToken,
    string? RefreshToken,
    IList<string>? Roles
);

public class SocialLoginCommandValidator : AbstractValidator<SocialLoginCommand>
{
    public SocialLoginCommandValidator()
    {
        RuleFor(x => x.Provider).Must(p => p is "Google" or "Facebook").WithMessage("مزوّد تسجيل الدخول غير مدعوم.");
        RuleFor(x => x.Token).NotEmpty();
    }
}

public class SocialLoginCommandHandler : IRequestHandler<SocialLoginCommand, SocialLoginResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ISocialAuthVerifier _verifier;
    private readonly IJwtService _jwt;

    public SocialLoginCommandHandler(IApplicationDbContext db, ISocialAuthVerifier verifier, IJwtService jwt)
    {
        _db = db;
        _verifier = verifier;
        _jwt = jwt;
    }

    public async Task<SocialLoginResult> Handle(SocialLoginCommand request, CancellationToken cancellationToken)
    {
        var profile = request.Provider == "Google"
            ? await _verifier.VerifyGoogleTokenAsync(request.Token, cancellationToken)
            : await _verifier.VerifyFacebookTokenAsync(request.Token, cancellationToken);

        if (profile is null)
            throw new UnauthorizedAccessException("فشل التحقق من حسابك، حاول تسجل الدخول تاني.");

        if (string.IsNullOrEmpty(profile.Email) || !profile.EmailVerified)
            throw new ConflictException("لازم يكون بريدك الإلكتروني مفعّل وظاهر في حسابك عشان تقدر تسجل بيه.");

        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email == profile.Email, cancellationToken);

        if (user is null)
        {
            if (!request.GradeId.HasValue || request.GradeId <= 0)
            {
                // مستخدم جديد ومحتاج يحدد مرحلته الدراسية الأول - مفيش أي حساب اتعمل لحد دلوقتي
                return new SocialLoginResult(NeedsProfileCompletion: true, profile.FullName, null, null, null, null, null);
            }

            var provider = request.Provider == "Google" ? AuthProviderType.Google : AuthProviderType.Facebook;

            user = new User
            {
                FullName = profile.FullName,
                Email = profile.Email,
                AuthProvider = provider,
                IsEmailVerified = true,
                GovernorateId = request.GovernorateId,
                CenterId = request.CenterId
            };

            var studentRole = await _db.Roles.FirstAsync(r => r.Name == "Student", cancellationToken);
            user.UserRoles.Add(new UserRole { Role = studentRole });

            _db.Users.Add(user);
            await _db.SaveChangesAsync(cancellationToken);

            _db.Students.Add(new Student
            {
                UserId = user.Id,
                GradeId = request.GradeId.Value,
                ReferralCode = await ReferralCodeGenerator.GenerateUniqueAsync(_db, cancellationToken),
            });
            await _db.SaveChangesAsync(cancellationToken);
        }
        else if (!user.IsActive)
        {
            // لازم نفحص هنا بالظبط زي LoginCommand - وإلا أي حساب معطّل/محظور من الإدارة
            // يقدر يلتف على الحظر بالكامل عن طريق تسجيل الدخول بجوجل/فيسبوك بدل الباسورد.
            throw new UnauthorizedAccessException("هذا الحساب غير مُفعّل، تواصل مع الدعم الفني.");
        }

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        if (roles.Count == 0)
            roles = ["Student"]; // احتياطي، الحالة العادية دايمًا بترجع دور واحد على الأقل

        var accessToken = _jwt.GenerateAccessToken(user, roles, await PermissionResolver.GetPermissionCodesAsync(_db, roles, cancellationToken));
        var refreshToken = _jwt.GenerateRefreshToken();

        _db.RefreshTokens.Add(RefreshTokenFactory.Create(user.Id, refreshToken, _jwt, Guid.NewGuid(), request.DeviceInfo, request.IpAddress));
        await _db.SaveChangesAsync(cancellationToken);

        return new SocialLoginResult(false, null, user.Id, user.FullName, accessToken, refreshToken, roles);
    }
}
