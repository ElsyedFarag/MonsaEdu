using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Helpers;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Commands.VerifyEmail;

public record VerifyEmailCommand(int UserId, string Code) : IRequest<Unit>;

public class VerifyEmailCommandValidator : AbstractValidator<VerifyEmailCommand>
{
    public VerifyEmailCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty();
    }
}

public class VerifyEmailCommandHandler : IRequestHandler<VerifyEmailCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;

    public VerifyEmailCommandHandler(IApplicationDbContext db, IPasswordHasher hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    public async Task<Unit> Handle(VerifyEmailCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users.FindAsync(new object[] { request.UserId }, cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        var otp = await OtpVerifier.FindValidAsync(_db, _hasher, request.UserId, "EmailVerify", request.Code, cancellationToken);

        if (otp is null)
            throw new ConflictException("الكود غير صحيح أو منتهي الصلاحية.");

        otp.IsUsed = true;
        user.IsEmailVerified = true;
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
