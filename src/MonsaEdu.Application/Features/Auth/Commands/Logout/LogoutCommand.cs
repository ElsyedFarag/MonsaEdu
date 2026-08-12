using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Auth.Commands.Logout;

// تسجيل الخروج من الجهاز الحالي فقط - بيلغي رمز التحديث (Refresh Token) بتاع الجلسة دي بس،
// وباقي جلسات المستخدم على أجهزة تانية بتفضل شغالة
public record LogoutCommand(int UserId, string RefreshToken) : IRequest<Unit>;

public class LogoutCommandValidator : AbstractValidator<LogoutCommand>
{
    public LogoutCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public class LogoutCommandHandler : IRequestHandler<LogoutCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly IJwtService _jwt;

    public LogoutCommandHandler(IApplicationDbContext db, IJwtService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    public async Task<Unit> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var hashed = _jwt.HashRefreshToken(request.RefreshToken);

        var token = await _db.RefreshTokens
            .FirstOrDefaultAsync(t => t.UserId == request.UserId && t.Token == hashed, cancellationToken);

        // ما بنرميش خطأ لو مش لاقيينه - تسجيل الخروج لازم ينجح دايمًا من ناحية المستخدم،
        // حتى لو الرمز كان منتهي أو ملغي بالفعل
        if (token is not null && !token.IsRevoked)
        {
            token.IsRevoked = true;
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Unit.Value;
    }
}
