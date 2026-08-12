namespace MonsaEdu.Infrastructure.Notifications;

// إعدادات الإشعارات الخارجية - بتتقرأ من قسم "Notifications" في appsettings.json (أو متغيرات البيئة/Secrets في الإنتاج)
// كل قناة ليها Enabled منفصل: لو false بيرجع نفس سلوك الـ Stub القديم (تسجيل في اللوج بس) من غير ما يحتاج بيانات اعتماد حقيقية
public class NotificationSettings
{
    public EmailSettings Email { get; set; } = new();
    public TwilioSettings Sms { get; set; } = new();
    public TwilioSettings WhatsApp { get; set; } = new();
}

public class EmailSettings
{
    public bool Enabled { get; set; }
    public string SmtpHost { get; set; } = "";
    public int SmtpPort { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string FromEmail { get; set; } = "";
    public string FromName { get; set; } = "";
}

// إعدادات Twilio - نفس البنية مستخدمة لل SMS ولل WhatsApp (Twilio بيقدم القناتين بنفس الـ API)
public class TwilioSettings
{
    public bool Enabled { get; set; }
    public string AccountSid { get; set; } = "";
    public string AuthToken { get; set; } = "";

    // للـ SMS: رقم Twilio عادي مثل "+15551234567"
    // للـ WhatsApp: رقم WhatsApp Sandbox/Business مثل "whatsapp:+14155238886"
    public string FromNumber { get; set; } = "";
}
