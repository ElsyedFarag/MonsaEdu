using System.Globalization;
using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Constants;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Admin.Commands.UpdatePlatformSettings;

public record UpdatePlatformSettingsCommand(decimal TeacherRevenueSharePercentage, bool EducationalContentAiEnabled, bool StudyAssistantAiEnabled)
    : IRequest<Unit>, ICacheInvalidatingCommand
{
    // بيمسح كاش الإعدادات نفسها (عشان أي قراءة تالية ترجّع القيمة الجديدة) - القيمة دي مش بتتقرأ
    // من كاش داخل ConfirmPaymentCommand عمدًا (راجع الكومنت هناك)، فمفيش داعي لمفتاح تاني هنا
    public string[] CacheKeysToInvalidate => ["settings:platform"];
}

public class UpdatePlatformSettingsCommandValidator : AbstractValidator<UpdatePlatformSettingsCommand>
{
    public UpdatePlatformSettingsCommandValidator()
    {
        // من 0 (المدرس ملوش نصيب خالص) لـ 100 (كل قيمة الاشتراك للمدرس، مفيش نصيب للمنصة) -
        // نطاق منطقي لنسبة مئوية، والتحقق هنا بيمنع الأدمن يدخل قيمة غلط بالغلط (زي 700 بدل 70)
        RuleFor(x => x.TeacherRevenueSharePercentage).InclusiveBetween(0, 100);
    }
}

public class UpdatePlatformSettingsCommandHandler : IRequestHandler<UpdatePlatformSettingsCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public UpdatePlatformSettingsCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(UpdatePlatformSettingsCommand request, CancellationToken cancellationToken)
    {
        var keys = new[]
        {
            PlatformSettingKeys.TeacherRevenueSharePercentage,
            PlatformSettingKeys.EducationalContentAiEnabled,
            PlatformSettingKeys.StudyAssistantAiEnabled,
        };
        var existing = await _db.SystemSettings.Where(s => keys.Contains(s.Key)).ToListAsync(cancellationToken);

        void Upsert(string key, string value, string description)
        {
            var setting = existing.FirstOrDefault(s => s.Key == key);
            if (setting is null)
                _db.SystemSettings.Add(new SystemSetting { Key = key, Value = value, Description = description });
            else
                setting.Value = value;
        }

        Upsert(
            PlatformSettingKeys.TeacherRevenueSharePercentage,
            request.TeacherRevenueSharePercentage.ToString(CultureInfo.InvariantCulture),
            "نسبة أتعاب المدرس (٪) من قيمة كل اشتراك ناجح - راجع ConfirmPaymentCommand");

        Upsert(
            PlatformSettingKeys.EducationalContentAiEnabled,
            request.EducationalContentAiEnabled.ToString(CultureInfo.InvariantCulture),
            "تفعيل/تعطيل ميزتي توليد الأسئلة وتلخيص الدروس بالذكاء الاصطناعي من لوحة تحكم الأدمن (بند 3.14)");

        Upsert(
            PlatformSettingKeys.StudyAssistantAiEnabled,
            request.StudyAssistantAiEnabled.ToString(CultureInfo.InvariantCulture),
            "تفعيل/تعطيل المساعد الدراسي وخطة المذاكرة المقترحة بالذكاء الاصطناعي من لوحة تحكم الأدمن (بند 3.14)");

        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
