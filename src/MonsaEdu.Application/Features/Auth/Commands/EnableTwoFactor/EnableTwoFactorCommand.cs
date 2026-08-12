using MediatR;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Commands.EnableTwoFactor;

// تفعيل اختياري لـ 2FA من إعدادات الحساب - متاح لأي مستخدم (حتى لو دوره مش من الأدوار الإلزامية)،
// بيتفعّل فورًا من غير خطوة تأكيد إضافية لأن آلية التحقق نفسها (كود بريد إلكتروني) ما فيهاش
// "سر" يتحفظ زي مفتاح تطبيقات المصادقة (TOTP) يحتاج تأكيد إنه اتحفظ صح
public record EnableTwoFactorCommand(int UserId) : IRequest<Unit>;

public class EnableTwoFactorCommandHandler : IRequestHandler<EnableTwoFactorCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public EnableTwoFactorCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(EnableTwoFactorCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users.FindAsync(new object[] { request.UserId }, cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        user.TwoFactorEnabled = true;
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
