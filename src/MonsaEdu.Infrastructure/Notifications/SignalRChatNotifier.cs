using Microsoft.AspNetCore.SignalR;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Infrastructure.Hubs;

namespace MonsaEdu.Infrastructure.Notifications;

public class SignalRChatNotifier : IChatNotifier
{
    private readonly IHubContext<ChatHub> _hub;

    public SignalRChatNotifier(IHubContext<ChatHub> hub) => _hub = hub;

    // بيبعت حدث "newMessage" لمجموعة المستخدم المستقبِل بس - لو مش متصل دلوقتي، الحدث بيتفقد بهدوء
    // (الرسالة نفسها اتسجلت في قاعدة البيانات بالفعل قبل النداء ده، فمفيش فقدان بيانات)
    public Task NotifyNewMessageAsync(int recipientUserId, object message, CancellationToken cancellationToken = default) =>
        _hub.Clients.Group(ChatHub.GroupName(recipientUserId.ToString())).SendAsync("newMessage", message, cancellationToken);

    public Task NotifyLessonDiscussionAsync(int lessonId, string eventName, object payload, CancellationToken cancellationToken = default) =>
        _hub.Clients.Group(ChatHub.LessonDiscussionGroupName(lessonId)).SendAsync(eventName, payload, cancellationToken);

    public Task NotifyCourseDiscussionAsync(int courseId, string eventName, object payload, CancellationToken cancellationToken = default) =>
        _hub.Clients.Group(ChatHub.CourseDiscussionGroupName(courseId)).SendAsync(eventName, payload, cancellationToken);
}
