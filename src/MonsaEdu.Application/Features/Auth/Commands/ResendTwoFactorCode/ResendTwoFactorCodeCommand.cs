using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Helpers;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Auth.Commands.ResendTwoFactorCode;

// إعادة إرسال كود الـ 2FA (زر "لم يوصلني الكود" في شاشة تسجيل الدخول) - نقطة النهاية دي مش
// Authenticated (المستخدم لسه في نص عملية الدخول)، فعمدًا ما بترميش أي خطأ لو المستخدم مش موجود
// أو مش محتاج 2FA أصلًا - عشان محدش يقدر يستخدمها كوسيلة يتأكد بيها إن إيميل/رقم معيّن مسجّل بالفعل
public record ResendTwoFactorCodeCommand(int UserId) : IRequest<Unit>;

public class ResendTwoFactorCodeCommandHandler : IRequestHandler<ResendTwoFactorCodeCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly INotificationDispatcher _dispatcher;
    private readonly IPasswordHasher _hasher;

    public ResendTwoFactorCodeCommandHandler(IApplicationDbContext db, INotificationDispatcher dispatcher, IPasswordHasher hasher)
    {
        _db = db;
        _dispatcher = dispatcher;
        _hasher = hasher;
    }

    public async Task<Unit> Handle(ResendTwoFactorCodeCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken);

        if (user is null || !user.IsActive) return Unit.Value;

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        if (!TwoFactorPolicy.IsRequired(roles, user.TwoFactorEnabled)) return Unit.Value;

        await TwoFactorChallengeSender.SendAsync(_db, _dispatcher, _hasher, user, cancellationToken);
        return Unit.Value;
    }
}
