using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Admin.Commands.ToggleUserActive;

// تفعيل/تعطيل حساب مستخدم (حظر) من لوحة الإدارة
public record ToggleUserActiveCommand(int UserId, bool IsActive, int PerformedByAdminId) : IRequest<Unit>;

public class ToggleUserActiveCommandHandler : IRequestHandler<ToggleUserActiveCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public ToggleUserActiveCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(ToggleUserActiveCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        user.IsActive = request.IsActive;

        if (!request.IsActive)
        {
            // عند التعطيل، لازم نبطل كل الـ Refresh Tokens النشطة فورًا - وإلا أي جلسة مفتوحة
            // بالفعل هتفضل تقدر تجدد نفسها (silent refresh) وتستمر شغالة رغم الحظر.
            var activeTokens = await _db.RefreshTokens
                .Where(t => t.UserId == user.Id && !t.IsRevoked && t.ExpiresAt > DateTime.UtcNow)
                .ToListAsync(cancellationToken);
            foreach (var token in activeTokens)
                token.IsRevoked = true;
        }

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = request.PerformedByAdminId,
            Action = request.IsActive ? "ActivateUser" : "DeactivateUser",
            EntityName = nameof(User),
            EntityId = user.Id
        });

        await _db.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
