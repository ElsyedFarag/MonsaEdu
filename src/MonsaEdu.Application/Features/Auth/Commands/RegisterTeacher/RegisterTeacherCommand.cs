using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Helpers;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Auth.Commands.SendEmailVerification;
using MonsaEdu.Application.Features.Auth.Commands.SendPhoneVerification;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Commands.RegisterTeacher;

// تسجيل مدرس جديد - الحساب بيتعمل فورًا لكن يفضل غير معتمد (IsApproved = false)
// لحد ما الإدارة توافق عليه (راجع ApproveTeacherCommand)، وما ينفعش ينشئ مواد إلا بعد الاعتماد
public record RegisterTeacherCommand(
    string FullName,
    string? Email,
    string? Phone,
    string Password,
    string? Bio,
    int? GovernorateId,
    int? CenterId,
    string? DeviceInfo = null,
    string? IpAddress = null
) : IRequest<RegisterTeacherResult>;

public record RegisterTeacherResult(int UserId, int TeacherId, string AccessToken, string RefreshToken);

public class RegisterTeacherCommandValidator : AbstractValidator<RegisterTeacherCommand>
{
    public RegisterTeacherCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.Email) || !string.IsNullOrWhiteSpace(x.Phone))
            .WithMessage("لازم تدخل البريد الإلكتروني أو رقم الهاتف.");
    }
}

public class RegisterTeacherCommandHandler : IRequestHandler<RegisterTeacherCommand, RegisterTeacherResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtService _jwt;
    private readonly ISender _mediator;

    public RegisterTeacherCommandHandler(IApplicationDbContext db, IPasswordHasher hasher, IJwtService jwt, ISender mediator)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
        _mediator = mediator;
    }

    public async Task<RegisterTeacherResult> Handle(RegisterTeacherCommand request, CancellationToken cancellationToken)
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

        var teacherRole = await _db.Roles.FirstAsync(r => r.Name == "Teacher", cancellationToken);
        user.UserRoles.Add(new UserRole { Role = teacherRole });

        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        var teacher = new Teacher
        {
            UserId = user.Id,
            Bio = request.Bio,
            IsApproved = false // لازم اعتماد من الإدارة قبل ما ينشر أي محتوى
        };
        _db.Teachers.Add(teacher);
        await _db.SaveChangesAsync(cancellationToken);

        var permissions = await PermissionResolver.GetPermissionCodesAsync(_db, new[] { "Teacher" }, cancellationToken);
        var accessToken = _jwt.GenerateAccessToken(user, new[] { "Teacher" }, permissions);
        var refreshToken = _jwt.GenerateRefreshToken();

        _db.RefreshTokens.Add(RefreshTokenFactory.Create(user.Id, refreshToken, _jwt, Guid.NewGuid(), request.DeviceInfo, request.IpAddress));
        await _db.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrEmpty(user.Email))
            await _mediator.Send(new SendEmailVerificationCommand(user.Id), cancellationToken);
        if (!string.IsNullOrEmpty(user.Phone))
            await _mediator.Send(new SendPhoneVerificationCommand(user.Id), cancellationToken);

        return new RegisterTeacherResult(user.Id, teacher.Id, accessToken, refreshToken);
    }
}
