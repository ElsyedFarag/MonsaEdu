using System.Net;
using System.Net.Http.Headers;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Infrastructure.Notifications;

// تنفيذ حقيقي لإرسال الإشعارات:
// - البريد الإلكتروني: عن طريق SMTP (يشتغل مع Gmail SMTP، SendGrid SMTP relay، أو أي استضافة عادية)
// - SMS/WhatsApp: عن طريق Twilio REST API مباشرة بـ HttpClient (من غير أي مكتبة/SDK خارجية إضافية)
// - Push: لسه Stub، لأن مفيش تخزين لتوكنات الأجهزة في قاعدة البيانات دلوقتي (يحتاج تطبيق موبايل حقيقي أولًا)
//
// لو أي قناة مش مفعّلة (Enabled=false) في الإعدادات، بترجع لنفس سلوك الـ Stub القديم (تسجيل في اللوج بس)
// عشان التطبيق يفضل شغال بأمان من غير ما يحتاج بيانات اعتماد حقيقية من أول تشغيل
public class RealNotificationDispatcher : INotificationDispatcher
{
    private readonly NotificationSettings _settings;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<RealNotificationDispatcher> _logger;

    public RealNotificationDispatcher(
        IOptions<NotificationSettings> settings, IHttpClientFactory httpClientFactory, ILogger<RealNotificationDispatcher> logger)
    {
        _settings = settings.Value;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task SendEmailAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        if (!_settings.Email.Enabled)
        {
            _logger.LogInformation("[Email Stub] إلى: {Email} | الموضوع: {Subject}", toEmail, subject);
            return;
        }

        using var client = new SmtpClient(_settings.Email.SmtpHost, _settings.Email.SmtpPort)
        {
            EnableSsl = _settings.Email.EnableSsl,
            Credentials = new NetworkCredential(_settings.Email.Username, _settings.Email.Password)
        };

        using var message = new MailMessage
        {
            From = new MailAddress(_settings.Email.FromEmail, _settings.Email.FromName),
            Subject = subject,
            Body = body,
            IsBodyHtml = false
        };
        message.To.Add(toEmail);

        try
        {
            await client.SendMailAsync(message, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "فشل إرسال بريد إلى {Email}", toEmail);
            throw;
        }
    }

    public Task SendSmsAsync(string toPhone, string message, CancellationToken cancellationToken = default)
        => SendViaTwilioAsync(_settings.Sms, toPhone, message, isWhatsApp: false, cancellationToken);

    public Task SendWhatsAppAsync(string toPhone, string message, CancellationToken cancellationToken = default)
        => SendViaTwilioAsync(_settings.WhatsApp, toPhone, message, isWhatsApp: true, cancellationToken);

    public Task SendPushAsync(int userId, string title, string body, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[Push Stub] للمستخدم: {UserId} | العنوان: {Title}", userId, title);
        return Task.CompletedTask;
    }

    private async Task SendViaTwilioAsync(TwilioSettings settings, string toPhone, string message, bool isWhatsApp, CancellationToken cancellationToken)
    {
        var channelName = isWhatsApp ? "WhatsApp" : "SMS";

        if (!settings.Enabled)
        {
            _logger.LogInformation("[{Channel} Stub] إلى: {Phone} | الرسالة: {Message}", channelName, toPhone, message);
            return;
        }

        var client = _httpClientFactory.CreateClient();
        var authBytes = Encoding.ASCII.GetBytes($"{settings.AccountSid}:{settings.AuthToken}");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(authBytes));

        var form = new Dictionary<string, string>
        {
            ["To"] = isWhatsApp ? $"whatsapp:{toPhone}" : toPhone,
            ["From"] = settings.FromNumber,
            ["Body"] = message
        };

        var response = await client.PostAsync(
            $"https://api.twilio.com/2010-04-01/Accounts/{settings.AccountSid}/Messages.json",
            new FormUrlEncodedContent(form),
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("فشل إرسال {Channel} عبر Twilio: {Status} - {Error}", channelName, response.StatusCode, error);
            throw new InvalidOperationException($"Twilio request failed: {response.StatusCode}");
        }
    }
}
