using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Payments.Commands.ToggleCouponActive;

// تفعيل/تعطيل كوبون من لوحة الإدارة (بدل حذفه، عشان يفضل سجل الاستخدام القديم سليم)
public record ToggleCouponActiveCommand(int CouponId, bool IsActive) : IRequest<Unit>;

public class ToggleCouponActiveCommandHandler : IRequestHandler<ToggleCouponActiveCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public ToggleCouponActiveCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(ToggleCouponActiveCommand request, CancellationToken cancellationToken)
    {
        var coupon = await _db.Coupons.FirstOrDefaultAsync(c => c.Id == request.CouponId, cancellationToken)
            ?? throw new NotFoundException(nameof(Coupon), request.CouponId);

        coupon.IsActive = request.IsActive;

        await _db.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
