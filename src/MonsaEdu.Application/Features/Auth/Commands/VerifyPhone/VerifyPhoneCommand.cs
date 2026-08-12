using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Helpers;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Commands.VerifyPhone;

public record VerifyPhoneCommand(int UserId, string Code) : IRequest<Unit>;

public class VerifyPhoneCommandValidator : AbstractValidator<VerifyPhoneCommand>
{
    public VerifyPhoneCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty();
    }
}

public class VerifyPhoneCommandHandler : IRequestHandler<VerifyPhoneCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;

    public VerifyPhoneCommandHandler(IApplicationDbContext db, IPasswordHasher hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    public async Task<Unit> Handle(VerifyPhoneCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users.FindAsync(new object[] { request.UserId }, cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        var otp = await OtpVerifier.FindValidAsync(_db, _hasher, request.UserId, "PhoneVerify", request.Code, cancellationToken);

        if (otp is null)
            throw new ConflictException("الكود غير صحيح أو منتهي الصلاحية.");

        otp.IsUsed = true;
        user.IsPhoneVerified = true;
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
