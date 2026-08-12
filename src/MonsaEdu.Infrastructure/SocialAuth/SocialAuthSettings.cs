namespace MonsaEdu.Infrastructure.SocialAuth;

// إعدادات تسجيل الدخول الاجتماعي - بتتقرأ من قسم "SocialAuth" في appsettings.json
public class SocialAuthSettings
{
    public GoogleAuthSettings Google { get; set; } = new();
    public FacebookAuthSettings Facebook { get; set; } = new();
}

public class GoogleAuthSettings
{
    // Client ID بتاع تطبيقك في Google Cloud Console - لازم يتحط عشان نتأكد إن التوكن صادر لتطبيقنا تحديدًا (aud claim)
    public string ClientId { get; set; } = "";
}

public class FacebookAuthSettings
{
    public string AppId { get; set; } = "";
    public string AppSecret { get; set; } = "";
}
