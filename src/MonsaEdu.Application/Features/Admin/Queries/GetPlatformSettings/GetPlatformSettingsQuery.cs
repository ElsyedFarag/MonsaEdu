using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Constants;
using System.Globalization;

namespace MonsaEdu.Application.Features.Admin.Queries.GetPlatformSettings;

// إعدادات عامة للمنصة قابلة للتعديل من لوحة تحكم الأدمن، متخزّنة في جدول SystemSettings
// العام (Key/Value) - مش محتاجة Entity مخصصة ليها زي PaymentMethodSettings لأنها إعدادات
// مفردة (قيمة واحدة لكل مفتاح) مش صفوف متكررة لكل عنصر (زي وسيلة دفع أو محافظة)
public record GetPlatformSettingsQuery : IRequest<PlatformSettingsDto>, ICacheableQuery
{
    public string? CacheKey => "settings:platform";
}

public record PlatformSettingsDto(decimal TeacherRevenueSharePercentage, bool EducationalContentAiEnabled, bool StudyAssistantAiEnabled);

public class GetPlatformSettingsQueryHandler : IRequestHandler<GetPlatformSettingsQuery, PlatformSettingsDto>
{
    private readonly IApplicationDbContext _db;

    public GetPlatformSettingsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PlatformSettingsDto> Handle(GetPlatformSettingsQuery request, CancellationToken cancellationToken)
    {
        var settings = await _db.SystemSettings
            .Where(s => s.Key == PlatformSettingKeys.TeacherRevenueSharePercentage ||
                        s.Key == PlatformSettingKeys.EducationalContentAiEnabled ||
                        s.Key == PlatformSettingKeys.StudyAssistantAiEnabled)
            .ToListAsync(cancellationToken);

        var teacherShareRaw = settings.FirstOrDefault(s => s.Key == PlatformSettingKeys.TeacherRevenueSharePercentage)?.Value;
        var teacherShare = teacherShareRaw is not null &&
            decimal.TryParse(teacherShareRaw, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : PlatformSettingKeys.DefaultTeacherRevenueSharePercentage;

        bool ReadFlag(string key)
        {
            var raw = settings.FirstOrDefault(s => s.Key == key)?.Value;
            return raw is not null && bool.TryParse(raw, out var value) ? value : PlatformSettingKeys.DefaultAiFeatureEnabled;
        }

        return new PlatformSettingsDto(
            teacherShare,
            ReadFlag(PlatformSettingKeys.EducationalContentAiEnabled),
            ReadFlag(PlatformSettingKeys.StudyAssistantAiEnabled));
    }
}
