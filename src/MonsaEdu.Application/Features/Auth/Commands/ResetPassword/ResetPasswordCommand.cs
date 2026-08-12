using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Helpers;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Auth.Commands.ResetPassword;

// إتمام استعادة كلمة المرور بالكود المرسل على البريد الإلكتروني.
// بعد النجاح، بيتم إلغاء كل جلسات المستخدم الحالية (Refresh Tokens) كإجراء أمان قياسي بعد تغيير كلمة المرور
public record ResetPasswordCommand(string Email, string Code, string NewPassword) : IRequest<Unit>;

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Code).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8);
    }
}

public class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;

    public ResetPasswordCommandHandler(IApplicationDbContext db, IPasswordHasher hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    public async Task<Unit> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);

        // نفس رسالة الخطأ سواء الإيميل أو الكود غلط - عشان محدش يقدر يتأكد من وجود إيميل معيّن بتجربة أكواد عشوائية
        const string genericError = "الكود غير صحيح أو منتهي الصلاحية.";

        if (user is null)
            throw new UnauthorizedAccessException(genericError);

        var otp = await OtpVerifier.FindValidAsync(_db, _hasher, user.Id, "PasswordReset", request.Code, cancellationToken);

        if (otp is null)
            throw new UnauthorizedAccessException(genericError);

        otp.IsUsed = true;
        user.PasswordHash = _hasher.Hash(request.NewPassword);

        // إلغاء كل الجلسات الحالية - إجراء أمان قياسي بعد أي تغيير لكلمة المرور
        var activeTokens = await _db.RefreshTokens
            .Where(t => t.UserId == user.Id && !t.IsRevoked)
            .ToListAsync(cancellationToken);
        foreach (var token in activeTokens)
            token.IsRevoked = true;

        await _db.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
