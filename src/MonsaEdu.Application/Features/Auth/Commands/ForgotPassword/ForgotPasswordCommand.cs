using System.Security.Cryptography;
using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Commands.ForgotPassword;

// طلب استعادة كلمة المرور - بيبعت كود مكوّن من 6 أرقام صالح لمدة 15 دقيقة على البريد الإلكتروني.
// بيرجع نفس الرد بالظبط سواء الإيميل موجود أو لأ، عشان محدش يقدر يعرف أي إيميلات مسجّلة في المنصة (Email Enumeration)
public record ForgotPasswordCommand(string Email) : IRequest<Unit>;

public class ForgotPasswordCommandValidator : AbstractValidator<ForgotPasswordCommand>
{
    public ForgotPasswordCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
    }
}

public class ForgotPasswordCommandHandler : IRequestHandler<ForgotPasswordCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly INotificationDispatcher _dispatcher;
    private readonly IPasswordHasher _hasher;

    public ForgotPasswordCommandHandler(IApplicationDbContext db, INotificationDispatcher dispatcher, IPasswordHasher hasher)
    {
        _db = db;
        _dispatcher = dispatcher;
        _hasher = hasher;
    }

    public async Task<Unit> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);

        // بنرجع بنجاح دايمًا حتى لو الإيميل مش موجود - نفس الرد بالظبط، عشان محدش يعرف أي إيميلات مسجّلة عندنا
        if (user is null || string.IsNullOrEmpty(user.Email))
            return Unit.Value;

        var code = RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString();

        _db.OtpCodes.Add(new OtpCode
        {
            UserId = user.Id,
            Code = _hasher.Hash(code),
            Purpose = "PasswordReset",
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            IsUsed = false
        });
        await _db.SaveChangesAsync(cancellationToken);

        await _dispatcher.SendEmailAsync(
            user.Email,
            "كود استعادة كلمة المرور",
            $"كود استعادة كلمة المرور بتاعك هو: {code}\nصالح لمدة 15 دقيقة. لو مطلبتش استعادة كلمة المرور، تجاهل الرسالة دي.",
            cancellationToken);

        return Unit.Value;
    }
}
