using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Notifications.Commands.SendNotification;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Jobs;

// مهمة مجدولة (يوميًا) - بتذكّر الطلاب المشتركين اللي لسه ما سلّموش واجب موعده النهائي بكرة.
// "بكرة بالظبط" (مش "خلال 24 ساعة") عشان يتبعت مرة واحدة بس طول ما المهمة بتشتغل مرة في اليوم
public class SendAssignmentDueReminderJob
{
    private readonly IApplicationDbContext _db;
    private readonly ISender _mediator;

    public SendAssignmentDueReminderJob(IApplicationDbContext db, ISender mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var targetDate = DateTime.UtcNow.Date.AddDays(1);

        var dueTomorrow = await _db.Assignments
            .Where(a => a.DueDate.Date == targetDate)
            .ToListAsync(cancellationToken);

        foreach (var assignment in dueTomorrow)
        {
            var submittedStudentIds = await _db.AssignmentSubmissions
                .Where(s => s.AssignmentId == assignment.Id)
                .Select(s => s.StudentId)
                .ToListAsync(cancellationToken);

            var pendingStudentUserIds = await _db.Subscriptions
                .Where(s => s.CourseId == assignment.CourseId && s.Status == SubscriptionStatus.Active
                    && !submittedStudentIds.Contains(s.StudentId))
                .Select(s => s.Student.User.Id)
                .Distinct()
                .ToListAsync(cancellationToken);

            if (pendingStudentUserIds.Count == 0) continue;

            await _mediator.Send(new SendNotificationCommand(
                pendingStudentUserIds,
                "تذكير: واجب هيقفل بكرة",
                $"واجب \"{assignment.Title}\" هيقفل بكرة، متنساش تسلّمه.",
                NotificationChannel.Email), cancellationToken);
        }
    }
}
