using Microsoft.Extensions.Options;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Infrastructure.Referrals;

public class ReferralSettingsProvider : IReferralSettingsProvider
{
    private readonly ReferralSettings _settings;

    public ReferralSettingsProvider(IOptions<ReferralSettings> options) => _settings = options.Value;

    public bool Enabled => _settings.Enabled;
    public decimal ReferrerRewardAmount => _settings.ReferrerRewardAmount;
    public decimal ReferredDiscountPercentage => _settings.ReferredDiscountPercentage;
}
