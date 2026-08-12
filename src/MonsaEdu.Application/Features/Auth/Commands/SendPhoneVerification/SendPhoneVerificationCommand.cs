using System.Security.Cryptography;
using MediatR;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Commands.SendPhoneVerification;

public record SendPhoneVerificationCommand(int UserId) : IRequest<Unit>;

public class SendPhoneVerificationCommandHandler : IRequestHandler<SendPhoneVerificationCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly INotificationDispatcher _dispatcher;
    private readonly IPasswordHasher _hasher;

    public SendPhoneVerificationCommandHandler(IApplicationDbContext db, INotificationDispatcher dispatcher, IPasswordHasher hasher)
    {
        _db = db;
        _dispatcher = dispatcher;
        _hasher = hasher;
    }

    public async Task<Unit> Handle(SendPhoneVerificationCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users.FindAsync(new object[] { request.UserId }, cancellationToken);
        if (user is null || string.IsNullOrEmpty(user.Phone) || user.IsPhoneVerified)
            return Unit.Value;

        var code = RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString();

        _db.OtpCodes.Add(new OtpCode
        {
            UserId = user.Id,
            Code = _hasher.Hash(code),
            Purpose = "PhoneVerify",
            ExpiresAt = DateTime.UtcNow.AddMinutes(15),
            IsUsed = false
        });
        await _db.SaveChangesAsync(cancellationToken);

        await _dispatcher.SendSmsAsync(user.Phone, $"كود تأكيد رقم الهاتف: {code}", cancellationToken);

        return Unit.Value;
    }
}
