namespace MonsaEdu.Application.Common.Interfaces;

// تجريد للإرسال الفوري (Real-time) عبر SignalR - التنفيذ الفعلي في طبقة الـ Infrastructure (ChatHub)
// بيسمح لطبقة الـ Application إنها تبعت "في رسالة جديدة" بدون ما تعرف حاجة عن SignalR نفسه
public interface IChatNotifier
{
    Task NotifyNewMessageAsync(int recipientUserId, object message, CancellationToken cancellationToken = default);

    // بث فوري لكل المنضمين لمجموعة نقاش درس معيّن (سؤال جديد/رد جديد/تصويت/حذف/تغيير حالة الحل)
    Task NotifyLessonDiscussionAsync(int lessonId, string eventName, object payload, CancellationToken cancellationToken = default);

    // نفس الفكرة بس لنقاش المادة العام (مش مربوط بدرس معيّن)
    Task NotifyCourseDiscussionAsync(int courseId, string eventName, object payload, CancellationToken cancellationToken = default);
}
