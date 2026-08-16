using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Common.Options;
using MonsaEdu.Domain.Constants;

namespace MonsaEdu.Application.Features.Admin.Queries.GetAiUsageSummary;

// ملخص استخدام وتكلفة ميزات الذكاء الاصطناعي المتقدمة (بند 3.14) للوحة تحكم الأدمن - عدد
// الاستدعاءات لكل ميزة (ناجحة/فاشلة) وتكلفة تقديرية (راجع AiUsageCostSettings عن حدود الدقة).
// افتراضيًا بيرجع إحصائية آخر 30 يوم، لكن بيدعم أي فترة (لعرض "من أول ما اتفعّلت" مثلًا)
public record GetAiUsageSummaryQuery(DateTime? FromDate = null, DateTime? ToDate = null) : IRequest<AiUsageSummaryDto>;

public record AiUsageFeatureSummaryDto(string FeatureKey, int SuccessfulCalls, int FailedOrUnavailableCalls, decimal EstimatedCostUsd);

public record AiUsageSummaryDto(
    DateTime FromDate, DateTime ToDate,
    int TotalSuccessfulCalls, int TotalFailedOrUnavailableCalls, decimal TotalEstimatedCostUsd,
    List<AiUsageFeatureSummaryDto> ByFeature);

public class GetAiUsageSummaryQueryHandler : IRequestHandler<GetAiUsageSummaryQuery, AiUsageSummaryDto>
{
    private readonly IApplicationDbContext _db;
    private readonly AiUsageCostSettings _costSettings;

    public GetAiUsageSummaryQueryHandler(IApplicationDbContext db, IOptions<AiUsageCostSettings> costSettings)
    {
        _db = db;
        _costSettings = costSettings.Value;
    }

    public async Task<AiUsageSummaryDto> Handle(GetAiUsageSummaryQuery request, CancellationToken cancellationToken)
    {
        var toDate = request.ToDate ?? DateTime.UtcNow;
        var fromDate = request.FromDate ?? toDate.AddDays(-30);

        var logs = await _db.AiUsageLogs
            .Where(l => l.CreatedAt >= fromDate && l.CreatedAt <= toDate)
            .GroupBy(l => l.FeatureKey)
            .Select(g => new
            {
                FeatureKey = g.Key,
                SuccessfulCalls = g.Count(l => l.WasSuccessful),
                FailedCalls = g.Count(l => !l.WasSuccessful),
            })
            .ToListAsync(cancellationToken);

        // بنضمن ظهور الأربع ميزات كلهم في التقرير حتى لو صفر استخدام - أوضح للأدمن من قايمة
        // ناقصة (يفرق بين "الميزة متستخدمش" و"مفيش بيانات خالص")
        var byFeature = AiUsageFeatureKeys.All
            .Select(key =>
            {
                var match = logs.FirstOrDefault(l => l.FeatureKey == key);
                var successfulCalls = match?.SuccessfulCalls ?? 0;
                return new AiUsageFeatureSummaryDto(
                    key, successfulCalls, match?.FailedCalls ?? 0, successfulCalls * _costSettings.GetCostForFeature(key));
            })
            .ToList();

        return new AiUsageSummaryDto(
            fromDate, toDate,
            byFeature.Sum(f => f.SuccessfulCalls),
            byFeature.Sum(f => f.FailedOrUnavailableCalls),
            byFeature.Sum(f => f.EstimatedCostUsd),
            byFeature);
    }
}
