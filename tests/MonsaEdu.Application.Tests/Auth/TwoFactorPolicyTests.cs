using MonsaEdu.Application.Common.Helpers;
using Xunit;

namespace MonsaEdu.Application.Tests.Auth;

// اختبارات منطقية بحتة (مفيش قاعدة بيانات ولا اعتماديات) للقرار المركزي "مين لازم يعمل 2FA؟"
public class TwoFactorPolicyTests
{
    [Fact]
    public void IsRequired_WhenUserEnabledItThemselves_ReturnsTrue()
    {
        var result = TwoFactorPolicy.IsRequired(new[] { "Student" }, userPreferenceEnabled: true);
        Assert.True(result);
    }

    [Fact]
    public void IsRequired_WhenNoMandatoryRolesAndUserDidNotEnableIt_ReturnsFalse()
    {
        var result = TwoFactorPolicy.IsRequired(new[] { "Teacher", "Admin" }, userPreferenceEnabled: false);
        Assert.False(result);
    }

    [Fact]
    public void IsMandatoryForRoles_WithCurrentConfiguration_IsAlwaysFalse()
    {
        // ملحوظة: مفيش أدوار إلزامية حاليًا (راجع التعليق في TwoFactorPolicy) - الاختبار ده
        // بيوثّق السلوك الحالي عمدًا، ولو حد ضاف دور إلزامي لازم يعدّل الاختبار ده كمان
        Assert.False(TwoFactorPolicy.IsMandatoryForRoles(new[] { "SuperAdmin", "Admin", "Teacher", "Student", "Parent" }));
    }
}
