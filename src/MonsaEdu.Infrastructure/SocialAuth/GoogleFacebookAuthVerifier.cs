using System.IdentityModel.Tokens.Jwt;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Infrastructure.SocialAuth;

// تحقق حقيقي من رموز Google وFacebook، من غير أي SDK خارجي (Google.Apis.Auth أو Facebook SDK) -
// بنستخدم نفس مكتبة System.IdentityModel.Tokens.Jwt الموجودة بالفعل في المشروع لتوقيع JWT بتاعنا.
//
// Google: بنجيب مفاتيح التوقيع العامة بتاعة Google (JWKS) ونتحقق من توقيع الـ ID Token بيها مباشرة.
// Facebook: مفيش JWT للتحقق من توقيعه، فبننادي Graph API's "debug_token" للتأكد إن التوكن حقيقي وصادر لتطبيقنا تحديدًا.
public class GoogleFacebookAuthVerifier : ISocialAuthVerifier
{
    private static readonly string[] GoogleValidIssuers = ["https://accounts.google.com", "accounts.google.com"];

    // كاش بسيط في الذاكرة لمفاتيح Google (JWKS) - مفيش داعي نجيبها من Google في كل طلب دخول،
    // وده بديل عملي عن استخدام Redis من غير ما نضيف بنية تحتية جديدة
    private static JsonWebKeySet? _cachedGoogleKeys;
    private static DateTime _googleKeysCachedAt = DateTime.MinValue;
    private static readonly SemaphoreSlim GoogleKeysLock = new(1, 1);

    private readonly SocialAuthSettings _settings;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<GoogleFacebookAuthVerifier> _logger;

    public GoogleFacebookAuthVerifier(
        IOptions<SocialAuthSettings> settings, IHttpClientFactory httpClientFactory, ILogger<GoogleFacebookAuthVerifier> logger)
    {
        _settings = settings.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<SocialAuthProfile?> VerifyGoogleTokenAsync(string idToken, CancellationToken cancellationToken = default)
    {
        try
        {
            var keys = await GetGoogleKeysAsync(cancellationToken);

            var validationParameters = new TokenValidationParameters
            {
                ValidIssuers = GoogleValidIssuers,
                ValidAudience = _settings.Google.ClientId,
                IssuerSigningKeys = keys.Keys,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(2)
            };

            var handler = new JwtSecurityTokenHandler();
            handler.ValidateToken(idToken, validationParameters, out var validatedToken);
            var payload = ((JwtSecurityToken)validatedToken).Payload;

            var sub = payload.TryGetValue("sub", out var subVal) ? subVal?.ToString() : null;
            if (string.IsNullOrEmpty(sub))
                return null;

            var email = payload.TryGetValue("email", out var emailVal) ? emailVal?.ToString() : null;
            var emailVerified = payload.TryGetValue("email_verified", out var verifiedVal)
                && bool.TryParse(verifiedVal?.ToString(), out var verified) && verified;
            var name = payload.TryGetValue("name", out var nameVal) ? nameVal?.ToString() : null;

            return new SocialAuthProfile(sub, email, emailVerified, name ?? email ?? "مستخدم Google");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "فشل التحقق من Google ID Token");
            return null;
        }
    }

    public async Task<SocialAuthProfile?> VerifyFacebookTokenAsync(string accessToken, CancellationToken cancellationToken = default)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();

            // 1) نتأكد إن التوكن ده حقيقي وصادر لتطبيقنا تحديدًا (مش توكن من تطبيق فيسبوك تاني)
            var appAccessToken = $"{_settings.Facebook.AppId}|{_settings.Facebook.AppSecret}";
            var debugUrl = $"https://graph.facebook.com/debug_token?input_token={Uri.EscapeDataString(accessToken)}&access_token={Uri.EscapeDataString(appAccessToken)}";
            var debugResponse = await client.GetAsync(debugUrl, cancellationToken);
            if (!debugResponse.IsSuccessStatusCode)
                return null;

            using var debugDoc = JsonDocument.Parse(await debugResponse.Content.ReadAsStringAsync(cancellationToken));
            var data = debugDoc.RootElement.GetProperty("data");
            var isValid = data.TryGetProperty("is_valid", out var validEl) && validEl.GetBoolean();
            var appId = data.TryGetProperty("app_id", out var appIdEl) ? appIdEl.GetString() : null;

            if (!isValid || appId != _settings.Facebook.AppId)
            {
                _logger.LogWarning("توكن Facebook مرفوض: is_valid={IsValid}, app_id={AppId}", isValid, appId);
                return null;
            }

            // 2) نجيب بيانات البروفايل الأساسية
            var meUrl = $"https://graph.facebook.com/me?fields=id,name,email&access_token={Uri.EscapeDataString(accessToken)}";
            var meResponse = await client.GetAsync(meUrl, cancellationToken);
            if (!meResponse.IsSuccessStatusCode)
                return null;

            using var meDoc = JsonDocument.Parse(await meResponse.Content.ReadAsStringAsync(cancellationToken));
            var root = meDoc.RootElement;
            var id = root.GetProperty("id").GetString()!;
            var email = root.TryGetProperty("email", out var emailEl) ? emailEl.GetString() : null;
            var name = root.TryGetProperty("name", out var nameEl) ? nameEl.GetString() : "مستخدم Facebook";

            // فيسبوك بترجع الإيميل بس لو مؤكد ومصرّح بيه - فمجرد وجوده هنا كافٍ لاعتباره موثّق
            return new SocialAuthProfile(id, email, EmailVerified: email is not null, name!);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "فشل التحقق من Facebook Access Token");
            return null;
        }
    }

    private async Task<JsonWebKeySet> GetGoogleKeysAsync(CancellationToken cancellationToken)
    {
        if (_cachedGoogleKeys is not null && DateTime.UtcNow - _googleKeysCachedAt < TimeSpan.FromHours(6))
            return _cachedGoogleKeys;

        await GoogleKeysLock.WaitAsync(cancellationToken);
        try
        {
            if (_cachedGoogleKeys is not null && DateTime.UtcNow - _googleKeysCachedAt < TimeSpan.FromHours(6))
                return _cachedGoogleKeys;

            var client = _httpClientFactory.CreateClient();
            var json = await client.GetStringAsync("https://www.googleapis.com/oauth2/v3/certs", cancellationToken);

            _cachedGoogleKeys = new JsonWebKeySet(json);
            _googleKeysCachedAt = DateTime.UtcNow;
            return _cachedGoogleKeys;
        }
        finally
        {
            GoogleKeysLock.Release();
        }
    }
}
