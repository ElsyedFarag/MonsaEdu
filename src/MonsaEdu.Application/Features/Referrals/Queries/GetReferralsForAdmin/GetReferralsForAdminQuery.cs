using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Referrals.Queries.GetReferralsForAdmin;

// نظرة عامة للإدارة على كل سجلات الإحالة في المنصة - لمتابعة/تدقيق النظام (تقارير)
public record GetReferralsForAdminQuery(ReferralStatus? Status = null, int Page = 1, int PageSize = 50)
    : IRequest<List<AdminReferralItemDto>>;

public record AdminReferralItemDto(
    int Id,
    string ReferrerFullName,
    string ReferrerReferralCode,
    string ReferredFullName,
    ReferralStatus Status,
    DateTime CreatedAt,
    DateTime? RewardedAt,
    decimal? RewardAmount
);

public class GetReferralsForAdminQueryHandler : IRequestHandler<GetReferralsForAdminQuery, List<AdminReferralItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetReferralsForAdminQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<AdminReferralItemDto>> Handle(GetReferralsForAdminQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Referrals.AsQueryable();
        if (request.Status.HasValue)
            query = query.Where(r => r.Status == request.Status.Value);

        return await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(r => new AdminReferralItemDto(
                r.Id,
                r.ReferrerStudent.User.FullName,
                r.ReferrerStudent.ReferralCode,
                r.ReferredUser.FullName,
                r.Status,
                r.CreatedAt,
                r.RewardedAt,
                r.RewardAmount))
            .ToListAsync(cancellationToken);
    }
}
