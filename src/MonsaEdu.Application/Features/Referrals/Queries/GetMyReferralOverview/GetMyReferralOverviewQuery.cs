using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Referrals.Queries.GetMyReferralOverview;

// نظرة عامة على نظام الإحالة بتاع الطالب الحالي: كوده، رصيد محفظته، وقائمة كل اللي اتحالوا منه
public record GetMyReferralOverviewQuery(int StudentId) : IRequest<MyReferralOverviewDto>;

public record MyReferralOverviewDto(
    string ReferralCode,
    decimal WalletBalance,
    bool ReferralSystemEnabled,
    decimal ReferrerRewardAmount,
    decimal ReferredDiscountPercentage,
    int TotalReferred,
    int TotalRewarded,
    List<ReferralItemDto> Referrals
);

public record ReferralItemDto(
    int Id,
    string ReferredFullName,
    ReferralStatus Status,
    DateTime CreatedAt,
    DateTime? RewardedAt,
    decimal? RewardAmount
);

public class GetMyReferralOverviewQueryHandler : IRequestHandler<GetMyReferralOverviewQuery, MyReferralOverviewDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IReferralSettingsProvider _settings;

    public GetMyReferralOverviewQueryHandler(IApplicationDbContext db, IReferralSettingsProvider settings)
    {
        _db = db;
        _settings = settings;
    }

    public async Task<MyReferralOverviewDto> Handle(GetMyReferralOverviewQuery request, CancellationToken cancellationToken)
    {
        var student = await _db.Students.FirstAsync(s => s.Id == request.StudentId, cancellationToken);

        var referrals = await _db.Referrals
            .Where(r => r.ReferrerStudentId == request.StudentId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReferralItemDto(
                r.Id,
                r.ReferredUser.FullName,
                r.Status,
                r.CreatedAt,
                r.RewardedAt,
                r.RewardAmount))
            .ToListAsync(cancellationToken);

        return new MyReferralOverviewDto(
            student.ReferralCode,
            student.WalletBalance,
            _settings.Enabled,
            _settings.ReferrerRewardAmount,
            _settings.ReferredDiscountPercentage,
            referrals.Count,
            referrals.Count(r => r.Status == ReferralStatus.Rewarded),
            referrals
        );
    }
}
