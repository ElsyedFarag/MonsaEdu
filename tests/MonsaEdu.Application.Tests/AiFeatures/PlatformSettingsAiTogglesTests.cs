using MonsaEdu.Application.Features.Admin.Commands.UpdatePlatformSettings;
using MonsaEdu.Application.Features.Admin.Queries.GetPlatformSettings;
using MonsaEdu.Application.Tests.Common;
using Xunit;

namespace MonsaEdu.Application.Tests.AiFeatures;

// إعدادات تفعيل/تعطيل ميزات الذكاء الاصطناعي من لوحة تحكم الأدمن (بند 3.14 في وثيقة المتطلبات) -
// مخزّنة في نفس جدول SystemSettings العام (Key/Value) المستخدم لباقي إعدادات المنصة
public class PlatformSettingsAiTogglesTests
{
    [Fact]
    public async Task Get_WithNoSettingsSavedYet_DefaultsAiTogglesToTrue()
    {
        using var db = TestDbContextFactory.Create();
        var handler = new GetPlatformSettingsQueryHandler(db);

        var result = await handler.Handle(new GetPlatformSettingsQuery(), CancellationToken.None);

        Assert.True(result.EducationalContentAiEnabled);
        Assert.True(result.StudyAssistantAiEnabled);
    }

    [Fact]
    public async Task Update_DisablingOneToggle_PersistsAndIsReflectedOnNextGet()
    {
        using var db = TestDbContextFactory.Create();
        var updateHandler = new UpdatePlatformSettingsCommandHandler(db);
        var getHandler = new GetPlatformSettingsQueryHandler(db);

        await updateHandler.Handle(
            new UpdatePlatformSettingsCommand(70m, EducationalContentAiEnabled: false, StudyAssistantAiEnabled: true),
            CancellationToken.None);

        var result = await getHandler.Handle(new GetPlatformSettingsQuery(), CancellationToken.None);

        Assert.False(result.EducationalContentAiEnabled);
        Assert.True(result.StudyAssistantAiEnabled);
    }

    [Fact]
    public async Task Update_CalledTwice_UpdatesExistingRowInsteadOfDuplicating()
    {
        using var db = TestDbContextFactory.Create();
        var updateHandler = new UpdatePlatformSettingsCommandHandler(db);
        var getHandler = new GetPlatformSettingsQueryHandler(db);

        await updateHandler.Handle(new UpdatePlatformSettingsCommand(70m, true, true), CancellationToken.None);
        await updateHandler.Handle(new UpdatePlatformSettingsCommand(80m, false, false), CancellationToken.None);

        var result = await getHandler.Handle(new GetPlatformSettingsQuery(), CancellationToken.None);

        Assert.Equal(80m, result.TeacherRevenueSharePercentage);
        Assert.False(result.EducationalContentAiEnabled);
        Assert.False(result.StudyAssistantAiEnabled);
        Assert.Equal(3, db.SystemSettings.Count()); // TeacherRevenueShare + الميزتين، مش أكتر
    }
}
