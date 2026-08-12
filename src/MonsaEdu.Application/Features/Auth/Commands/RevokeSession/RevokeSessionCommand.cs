using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Commands.RevokeSession;

// إلغاء جلسة/جهاز واحد محدد (عكس LogoutAllCommand اللي بيلغي كل حاجة) - المستخدم بيقدر يلغي
// جهاز قديم نسي يعمله تسجيل خروج منه من غير ما يأثر على جلسته الحالية أو باقي أجهزته
public record RevokeSessionCommand(int UserId, Guid SessionId) : IRequest<Unit>;

public class RevokeSessionCommandHandler : IRequestHandler<RevokeSessionCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public RevokeSessionCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(RevokeSessionCommand request, CancellationToken cancellationToken)
    {
        var tokens = await _db.RefreshTokens
            .Where(t => t.UserId == request.UserId && t.SessionId == request.SessionId && !t.IsRevoked)
            .ToListAsync(cancellationToken);

        if (tokens.Count == 0)
            throw new NotFoundException(nameof(RefreshToken), request.SessionId);

        foreach (var token in tokens)
            token.IsRevoked = true;

        await _db.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
