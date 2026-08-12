namespace MonsaEdu.Application.Common.Interfaces;

// طبقة تجريد للتحقق من رموز تسجيل الدخول الاجتماعي (Google/Facebook) - نفس فكرة باقي الخدمات الخارجية في المشروع.
// بيرجع null لو الرمز مش صالح أو مزوّر، عشان الطبقة اللي فوق (SocialLoginCommand) تقدر ترفض الطلب برسالة موحّدة
public interface ISocialAuthVerifier
{
    Task<SocialAuthProfile?> VerifyGoogleTokenAsync(string idToken, CancellationToken cancellationToken = default);
    Task<SocialAuthProfile?> VerifyFacebookTokenAsync(string accessToken, CancellationToken cancellationToken = default);
}

// بيانات موثّقة من المزوّد نفسه (مش من أي حاجة بيبعتها العميل من غير تحقق)
public record SocialAuthProfile(string ProviderUserId, string? Email, bool EmailVerified, string FullName);
