using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Commands.DeleteMyAccount;

// حذف ذاتي للحساب (إجراء لا رجعة فيه) - بيصفّر البيانات الشخصية المعرِّفة للهوية (الاسم، البريد،
// الهاتف، صورة البروفايل، كلمة المرور) عشان يبقى صف "مستخدم محذوف" مجهول الهوية، وده بيسمح
// بإعادة استخدام نفس البريد/الهاتف في حساب جديد لاحقًا (الفهرس الفريد بيسمح بقيم NULL متكررة).
// بنسيب البيانات المرتبطة (مدفوعات، اشتراكات، شهادات..) زي ما هي كسجل تاريخي/محاسبي مطلوب
// الاحتفاظ بيه قانونيًا (راجع سياسة الخصوصية بالفرونت اند) - بس مبقتش مرتبطة باسم/بيانات حقيقية.
public record DeleteMyAccountCommand(int UserId, string? Password) : IRequest<Unit>;

public class DeleteMyAccountCommandHandler : IRequestHandler<DeleteMyAccountCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;

    public DeleteMyAccountCommandHandler(IApplicationDbContext db, IPasswordHasher hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    public async Task<Unit> Handle(DeleteMyAccountCommand request, CancellationToken cancellationToken)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        if (user.IsDeleted)
            throw new ConflictException("الحساب ده محذوف بالفعل.");

        // المستخدمين اللي داخلين بكلمة مرور (Local) لازم يأكّدوها قبل الحذف - المستخدمين الداخلين
        // عن طريق جوجل/فيسبوك (PasswordHash فاضي) محميين أصلًا بجلسة الدخول الاجتماعي نفسها
        if (user.PasswordHash is not null)
        {
            if (string.IsNullOrEmpty(request.Password) || !_hasher.Verify(request.Password, user.PasswordHash))
                throw new ConflictException("كلمة المرور غير صحيحة.");
        }

        user.FullName = "مستخدم محذوف";
        user.Email = null;
        user.Phone = null;
        user.PasswordHash = null;
        user.ProfileImageUrl = null;
        user.IsActive = false;
        user.IsDeleted = true;
        user.DeletedAt = DateTime.UtcNow;

        // إلغاء كل جلسات الدخول الفعّالة فورًا
        var activeTokens = await _db.RefreshTokens
            .Where(t => t.UserId == user.Id && !t.IsRevoked)
            .ToListAsync(cancellationToken);
        foreach (var token in activeTokens)
            token.IsRevoked = true;

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            Action = "DeleteMyAccount",
            EntityName = nameof(User),
            EntityId = user.Id
        });

        await _db.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
