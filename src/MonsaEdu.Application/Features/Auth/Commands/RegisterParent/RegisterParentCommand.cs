using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Helpers;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Auth.Commands.SendEmailVerification;
using MonsaEdu.Application.Features.Auth.Commands.SendPhoneVerification;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Commands.RegisterParent;

public record RegisterParentCommand(
    string FullName,
    string? Email,
    string? Phone,
    string Password,
    string? DeviceInfo = null,
    string? IpAddress = null
) : IRequest<RegisterParentResult>;

public record RegisterParentResult(int UserId, int ParentId, string AccessToken, string RefreshToken);

public class RegisterParentCommandValidator : AbstractValidator<RegisterParentCommand>
{
    public RegisterParentCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.Email) || !string.IsNullOrWhiteSpace(x.Phone))
            .WithMessage("لازم تدخل البريد الإلكتروني أو رقم الهاتف.");
    }
}

public class RegisterParentCommandHandler : IRequestHandler<RegisterParentCommand, RegisterParentResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtService _jwt;
    private readonly ISender _mediator;

    public RegisterParentCommandHandler(IApplicationDbContext db, IPasswordHasher hasher, IJwtService jwt, ISender mediator)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
        _mediator = mediator;
    }

    public async Task<RegisterParentResult> Handle(RegisterParentCommand request, CancellationToken cancellationToken)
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
        };

        var parentRole = await _db.Roles.FirstAsync(r => r.Name == "Parent", cancellationToken);
        user.UserRoles.Add(new UserRole { Role = parentRole });

        _db.Users.Add(user);
        await _db.SaveChangesAsync(cancellationToken);

        var parent = new Parent { UserId = user.Id };
        _db.Parents.Add(parent);
        await _db.SaveChangesAsync(cancellationToken);

        var permissions = await PermissionResolver.GetPermissionCodesAsync(_db, new[] { "Parent" }, cancellationToken);
        var accessToken = _jwt.GenerateAccessToken(user, new[] { "Parent" }, permissions);
        var refreshToken = _jwt.GenerateRefreshToken();

        _db.RefreshTokens.Add(RefreshTokenFactory.Create(user.Id, refreshToken, _jwt, Guid.NewGuid(), request.DeviceInfo, request.IpAddress));
        await _db.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrEmpty(user.Email))
            await _mediator.Send(new SendEmailVerificationCommand(user.Id), cancellationToken);
        if (!string.IsNullOrEmpty(user.Phone))
            await _mediator.Send(new SendPhoneVerificationCommand(user.Id), cancellationToken);

        return new RegisterParentResult(user.Id, parent.Id, accessToken, refreshToken);
    }
}
