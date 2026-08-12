using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Helpers;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Auth.Queries.GetTwoFactorStatus;

// حالة 2FA للمستخدم الحالي - IsMandatory بيفرّق في الواجهة بين "مفعّل وممكن تقفله" و"مفعّل
// إلزاميًا ومش هيظهر زر تعطيل خالص" (راجع TwoFactorPolicy)
public record GetTwoFactorStatusQuery(int UserId) : IRequest<TwoFactorStatusDto>;

public record TwoFactorStatusDto(bool IsEnabled, bool IsMandatory);

public class GetTwoFactorStatusQueryHandler : IRequestHandler<GetTwoFactorStatusQuery, TwoFactorStatusDto>
{
    private readonly IApplicationDbContext _db;

    public GetTwoFactorStatusQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<TwoFactorStatusDto> Handle(GetTwoFactorStatusQuery request, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == request.UserId, cancellationToken)
            ?? throw new NotFoundException(nameof(User), request.UserId);

        var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
        var isMandatory = TwoFactorPolicy.IsMandatoryForRoles(roles);

        return new TwoFactorStatusDto(isMandatory || user.TwoFactorEnabled, isMandatory);
    }
}
