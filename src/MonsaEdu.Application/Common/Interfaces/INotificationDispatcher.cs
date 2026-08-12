namespace MonsaEdu.Application.Common.Interfaces;

// طبقة تجريد لإرسال الإشعارات عبر القنوات الخارجية - التنفيذ الفعلي (SendGrid/Twilio/Firebase..)
// بيتحدد في Infrastructure حسب مزوّد الخدمة اللي هيتم اختياره
public interface INotificationDispatcher
{
    Task SendEmailAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default);
    Task SendSmsAsync(string toPhone, string message, CancellationToken cancellationToken = default);
    Task SendPushAsync(int userId, string title, string body, CancellationToken cancellationToken = default);
    Task SendWhatsAppAsync(string toPhone, string message, CancellationToken cancellationToken = default);
}
