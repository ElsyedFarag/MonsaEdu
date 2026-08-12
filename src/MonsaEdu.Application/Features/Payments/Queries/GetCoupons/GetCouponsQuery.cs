using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Payments.Queries.GetCoupons;

// للإدارة: عرض كل الكوبونات (المخصصة لمادة معيّنة أو العامة لكل المواد)
public record GetCouponsQuery : IRequest<List<CouponItemDto>>;

public record CouponItemDto(
    int Id,
    string Code,
    DiscountType DiscountType,
    decimal DiscountValue,
    int? CourseId,
    string? CourseTitle,
    int? MaxUsage,
    int UsedCount,
    DateTime? ExpiryDate,
    bool IsActive,
    DateTime CreatedAt
);

public class GetCouponsQueryHandler : IRequestHandler<GetCouponsQuery, List<CouponItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetCouponsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<CouponItemDto>> Handle(GetCouponsQuery request, CancellationToken cancellationToken)
    {
        return await _db.Coupons
            .Include(c => c.Course)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new CouponItemDto(
                c.Id, c.Code, c.DiscountType, c.DiscountValue, c.CourseId, c.Course != null ? c.Course.Title : null,
                c.MaxUsage, c.UsedCount, c.ExpiryDate, c.IsActive, c.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
