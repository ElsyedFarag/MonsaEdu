using System.Security.Cryptography;
using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Commands.SendEmailVerification;

// بيبعت كود تحقق من 6 أرقام على بريد المستخدم، صالح لمدة 15 دقيقة. ما بيرميش أي خطأ لو مفيش بريد
// أو كان متحقق منه بالفعل - عملية غير حرجة، بتتنادى تلقائيًا بعد التسجيل وممكن المستخدم يطلبها تاني براحته
public record SendEmailVerificationCommand(int UserId) : IRequest<Unit>;

public class SendEmailVerificationCommandHandler : IRequestHandler<SendEmailVerificationCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly INotificationDispatcher _dispatcher;
    private readonly IPasswordHasher _hasher;

    public SendEmailVerificationCommandHandler(IApplicationDbContext db, INotificationDispatcher dispatcher, IPasswordHasher hasher)
    {
        _db = db;
        _dispatcher = dispatcher;
        _hasher = hasher;
    }

    public async Task<Unit> Handle(SendEmailVerificationCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users.FindAsync(new object[] { request.UserId }, cancellationToken);
        if (user is null || string.IsNullOrEmpty(user.Email) || user.IsEmailVerified)
            return Unit.Value;

        var code = RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString();

        // بنخزن Hash الكود (BCrypt) مش الكود نفسه - راجع كومنت OtpVerifier لشرح السبب
        _db.OtpCodes.Add(new OtpCode
        {
            UserId = user.Id,
            Code = _hasher.Hash(code),
            Purpose = "EmailVerify",
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            IsUsed = false
        });
        await _db.SaveChangesAsync(cancellationToken);

        await _dispatcher.SendEmailAsync(
            user.Email,
            "تأكيد البريد الإلكتروني",
            $"كود تأكيد البريد الإلكتروني بتاعك هو: {code}\nصالح لمدة 15 دقيقة.",
            cancellationToken);

        return Unit.Value;
    }
}
