using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Helpers;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Auth.Commands.SendEmailVerification;
using MonsaEdu.Application.Features.Auth.Commands.SendPhoneVerification;
using MonsaEdu.Domain.Entities;
using FluentValidation;

namespace MonsaEdu.Application.Features.Auth.Commands.Register;

// تسجيل مستخدم جديد (طالب افتراضيًا) - بيانات: الاسم، الهاتف، البريد، كلمة المرور، المحافظة، المركز، الصف
public record RegisterCommand(
    string FullName,
    string? Email,
    string? Phone,
    string Password,
    int? GovernorateId,
    int? CenterId,
    int GradeId,
    string? DeviceInfo = null,
    string? IpAddress = null,
    string? ReferralCode = null
) : IRequest<RegisterResult>;

public record RegisterResult(int UserId, string AccessToken, string RefreshToken, bool ReferralApplied);

public class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.Email) || !string.IsNullOrWhiteSpace(x.Phone))
            .WithMessage("لازم تدخل البريد الإلكتروني أو رقم الهاتف.");
        RuleFor(x => x.GradeId).GreaterThan(0);
    }
}

public class RegisterCommandHandler : IRequestHandler<RegisterCommand, RegisterResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtService _jwt;
    private readonly ISender _mediator;

    public RegisterCommandHandler(IApplicationDbContext db, IPasswordHasher hasher, IJwtService jwt, ISender mediator)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
        _mediator = mediator;
    }

    public async Task<RegisterResult> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var exists = await _db.Users.AnyAsync(u =>
            (request.Email != null && u.Email == request.Email) ||
            (request.Phone != null && u.Phone == request.Phone), cancellationToken);

        if (exists)
            throw new ConflictException("يوجد مستخدم بالفعل بنفس البريد الإلكتروني أو رقم الهاتف.");

        var user = new User
        {
            FullName = request.FullName,
            Email = request.Email,
            Phone = request.Phone,
            PasswordHash = _hasher.Hash(request.Password),
            GovernorateId = request.GovernorateId,
            CenterId = request.CenterId,
        };

        var studentRole = await _db.Roles.FirstAsync(r => r.Name == "Student", cancellationToken);
        user.UserRoles.Add(new UserRole { Role = studentRole });

        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        var student = new Student
        {
            UserId = user.Id,
            GradeId = request.GradeId,
            ReferralCode = await ReferralCodeGenerator.GenerateUniqueAsync(_db, cancellationToken),
        };
        _db.Students.Add(student);
        await _db.SaveChangesAsync(cancellationToken);

        // لو المستخدم الجديد اتسجّل بكود إحالة صحيح، بنربط سجل Referral جديد (Pending لحد ما يعمل
        // أول دفعة ناجحة - راجع ConfirmPaymentCommand). كود غير موجود بيتجاهل بصمت (متعمّد: مفيش داعي
        // نمنع تسجيل مستخدم جديد بسبب كود إحالة غلط أو منتهي الصلاحية)
        var referralApplied = false;
        if (!string.IsNullOrWhiteSpace(request.ReferralCode))
        {
            var normalizedCode = request.ReferralCode.Trim().ToUpperInvariant();
            var referrer = await _db.Students.FirstOrDefaultAsync(s => s.ReferralCode == normalizedCode, cancellationToken);

            // ميقدرش حد يحيل نفسه (نظريًا مستحيل هنا لأن الطالب لسه جديد، لكن بنتأكد لو حصل تلاعب بالـ Id)
            if (referrer != null && referrer.UserId != user.Id)
            {
                _db.Referrals.Add(new Referral
                {
                    ReferrerStudentId = referrer.Id,
                    ReferredUserId = user.Id,
                    ReferralCodeUsed = normalizedCode,
                    Status = Domain.Enums.ReferralStatus.Pending,
                });
                referralApplied = true;
            }
        }

        var permissions = await PermissionResolver.GetPermissionCodesAsync(_db, new[] { "Student" }, cancellationToken);
        var accessToken = _jwt.GenerateAccessToken(user, new[] { "Student" }, permissions);
        var refreshToken = _jwt.GenerateRefreshToken();

        _db.RefreshTokens.Add(RefreshTokenFactory.Create(user.Id, refreshToken, _jwt, Guid.NewGuid(), request.DeviceInfo, request.IpAddress));
        await _db.SaveChangesAsync(cancellationToken);

        // بنبعت كود التحقق تلقائيًا لأي قناة اتوصت (بريد/هاتف) - عملية غير حرجة، ما بتمنعش نجاح التسجيل لو فشلت
        if (!string.IsNullOrEmpty(user.Email))
            await _mediator.Send(new SendEmailVerificationCommand(user.Id), cancellationToken);
        if (!string.IsNullOrEmpty(user.Phone))
            await _mediator.Send(new SendPhoneVerificationCommand(user.Id), cancellationToken);

        return new RegisterResult(user.Id, accessToken, refreshToken, referralApplied);
    }
}
