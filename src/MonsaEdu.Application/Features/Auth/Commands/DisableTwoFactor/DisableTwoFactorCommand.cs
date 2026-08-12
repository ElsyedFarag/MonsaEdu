using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Helpers;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Commands.DisableTwoFactor;

// تعطيل 2FA - حاليًا مفيش أدوار إلزامية (راجع TwoFactorPolicy)، فالتعطيل متاح لأي مستخدم فعّلها
// بنفسه. الفحص هنا لسه موجود عمدًا عشان لو رجّعنا أدوار إلزامية لاحقًا يفضل الحظر شغال تلقائيًا
// من غير ما نحتاج نعدّل هنا تاني
public record DisableTwoFactorCommand(int UserId) : IRequest<Unit>;

public class DisableTwoFactorCommandHandler : IRequestHandler<DisableTwoFactorCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public DisableTwoFactorCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(DisableTwoFactorCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        if (TwoFactorPolicy.IsMandatoryForRoles(roles))
            throw new ConflictException("المصادقة الثنائية إلزامية لحسابك ومش ممكن تتقفل.");

        user.TwoFactorEnabled = false;
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
