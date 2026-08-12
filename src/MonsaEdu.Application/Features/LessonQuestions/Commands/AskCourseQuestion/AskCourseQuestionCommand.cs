using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.LessonQuestions.Common;
using MonsaEdu.Application.Features.Notifications.Commands.SendNotification;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.LessonQuestions.Commands.AskCourseQuestion;

// سؤال/استفسار عام على مستوى المادة كلها، مش مرتبط بدرس معيّن (زي "هل الامتحان النهائي هيشمل الفصل الرابع؟")
public record AskCourseQuestionCommand(
    int CourseId, int UserId, int? StudentId, int? TeacherId, bool IsPrivilegedStaff, string Body) : IRequest<int>;

public class AskCourseQuestionCommandValidator : AbstractValidator<AskCourseQuestionCommand>
{
    public AskCourseQuestionCommandValidator()
    {
        RuleFor(x => x.Body).NotEmpty().MaximumLength(2000);
    }
}

public class AskCourseQuestionCommandHandler : IRequestHandler<AskCourseQuestionCommand, int>
{
    private readonly IApplicationDbContext _db;
    private readonly ISender _mediator;
    private readonly IChatNotifier _chatNotifier;

    public AskCourseQuestionCommandHandler(IApplicationDbContext db, ISender mediator, IChatNotifier chatNotifier)
    {
        _db = db;
        _mediator = mediator;
        _chatNotifier = chatNotifier;
    }

    public async Task<int> Handle(AskCourseQuestionCommand request, CancellationToken cancellationToken)
    {
        var course = await LessonQuestionAccess.RequireCourseAccessAsync(
            _db, request.CourseId, request.StudentId, request.TeacherId, request.IsPrivilegedStaff, cancellationToken);

        var question = new LessonQuestion
        {
            LessonId = null,
            CourseId = request.CourseId,
            UserId = request.UserId,
            Body = request.Body.Trim(),
        };

        _db.LessonQuestions.Add(question);
        await _db.SaveChangesAsync(cancellationToken);

        var asker = await _db.Users.FirstAsync(u => u.Id == request.UserId, cancellationToken);

        var courseWithTeacher = await _db.Courses
            .Where(c => c.Id == request.CourseId)
            .Select(c => new { c.TeacherId, TeacherUserId = c.Teacher.UserId })
            .FirstAsync(cancellationToken);

        if (courseWithTeacher.TeacherId != request.TeacherId)
        {
            await _mediator.Send(new SendNotificationCommand(
                new List<int> { courseWithTeacher.TeacherUserId },
                "سؤال جديد على المادة",
                $"سؤال جديد على مادة \"{course.Title}\": {question.Body}",
                NotificationChannel.Email), cancellationToken);
        }

        await _chatNotifier.NotifyCourseDiscussionAsync(request.CourseId, "newQuestion", new
        {
            id = question.Id,
            userId = question.UserId,
            userFullName = asker.FullName,
            userImageUrl = asker.ProfileImageUrl,
            body = question.Body,
            isResolved = false,
            createdAt = question.CreatedAt,
            upvotesCount = 0,
            replies = Array.Empty<object>(),
        }, cancellationToken);

        return question.Id;
    }
}
