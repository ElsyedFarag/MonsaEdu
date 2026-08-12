using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Lookups.Queries.GetEnabledPaymentMethods;

public record GetEnabledPaymentMethodsQuery : IRequest<List<EnabledPaymentMethodDto>>, ICacheableQuery
{
    public string? CacheKey => "lookups:payment-methods:enabled";
}

public record EnabledPaymentMethodDto(PaymentMethod Method, string? DisplayNameAr, string? Instructions);

public class GetEnabledPaymentMethodsQueryHandler : IRequestHandler<GetEnabledPaymentMethodsQuery, List<EnabledPaymentMethodDto>>
{
    private readonly IApplicationDbContext _db;

    public GetEnabledPaymentMethodsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<EnabledPaymentMethodDto>> Handle(GetEnabledPaymentMethodsQuery request, CancellationToken cancellationToken)
    {
        var existing = await _db.PaymentMethodSettings.ToListAsync(cancellationToken);
        var result = new List<EnabledPaymentMethodDto>();

        // لو الإدارة لسه معدلتش حاجة، كل وسائل الدفع الأربعة بتفضل مفعّلة افتراضيًا
        foreach (var method in Enum.GetValues<PaymentMethod>())
        {
            var setting = existing.FirstOrDefault(s => s.Method == method);
            if (setting is not null && !setting.IsEnabled) continue;

            result.Add(new EnabledPaymentMethodDto(method, setting?.DisplayNameAr, setting?.Instructions));
        }

        return result;
    }
}
