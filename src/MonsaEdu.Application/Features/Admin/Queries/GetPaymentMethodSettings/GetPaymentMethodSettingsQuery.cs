using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Admin.Queries.GetPaymentMethodSettings;

public record GetPaymentMethodSettingsQuery : IRequest<List<PaymentMethodSettingDto>>;

public record PaymentMethodSettingDto(PaymentMethod Method, bool IsEnabled, string? DisplayNameAr, string? Instructions);

// بيرجّع صف لكل قيمة في enum PaymentMethod دايمًا (حتى لو لسه محتاجة تتظبط في قاعدة البيانات لأول مرة)
// عشان لوحة الإدارة تقدر تعرض وتعدّل كل وسائل الدفع الأربعة من غير الحاجة لعملية Seeding منفصلة
public class GetPaymentMethodSettingsQueryHandler : IRequestHandler<GetPaymentMethodSettingsQuery, List<PaymentMethodSettingDto>>
{
    private readonly IApplicationDbContext _db;

    public GetPaymentMethodSettingsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<PaymentMethodSettingDto>> Handle(GetPaymentMethodSettingsQuery request, CancellationToken cancellationToken)
    {
        var existing = await _db.PaymentMethodSettings.ToListAsync(cancellationToken);

        return Enum.GetValues<PaymentMethod>()
            .Select(method =>
            {
                var setting = existing.FirstOrDefault(s => s.Method == method);
                return new PaymentMethodSettingDto(
                    method,
                    setting?.IsEnabled ?? true,
                    setting?.DisplayNameAr,
                    setting?.Instructions);
            })
            .ToList();
    }
}
