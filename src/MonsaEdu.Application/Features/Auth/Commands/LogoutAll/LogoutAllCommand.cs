using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Auth.Commands.LogoutAll;

// تسجيل الخروج من كل الأجهزة - بيلغي كل رموز التحديث الفعّالة للمستخدم دفعة واحدة
// (مفيد لو الحساب اتخترق أو المستخدم عايز يتأكد إن أي جلسة قديمة اتقفلت)
public record LogoutAllCommand(int UserId) : IRequest<Unit>;

public class LogoutAllCommandHandler : IRequestHandler<LogoutAllCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public LogoutAllCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(LogoutAllCommand request, CancellationToken cancellationToken)
    {
        var activeTokens = await _db.RefreshTokens
            .Where(t => t.UserId == request.UserId && !t.IsRevoked)
            .ToListAsync(cancellationToken);

        foreach (var token in activeTokens)
            token.IsRevoked = true;

        await _db.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
