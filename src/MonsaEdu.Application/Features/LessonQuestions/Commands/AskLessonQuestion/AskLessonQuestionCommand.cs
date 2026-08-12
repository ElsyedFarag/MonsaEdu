using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.LessonQuestions.Common;
using MonsaEdu.Application.Features.Notifications.Commands.SendNotification;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.LessonQuestions.Commands.AskLessonQuestion;

public record AskLessonQuestionCommand(
    int LessonId, int UserId, int? StudentId, int? TeacherId, bool IsPrivilegedStaff, string Body) : IRequest<int>;

public class AskLessonQuestionCommandValidator : AbstractValidator<AskLessonQuestionCommand>
{
    public AskLessonQuestionCommandValidator()
    {
        RuleFor(x => x.Body).NotEmpty().MaximumLength(2000);
    }
}

public class AskLessonQuestionCommandHandler : IRequestHandler<AskLessonQuestionCommand, int>
{
    private readonly IApplicationDbContext _db;
    private readonly ISender _mediator;
    private readonly IChatNotifier _chatNotifier;

    public AskLessonQuestionCommandHandler(IApplicationDbContext db, ISender mediator, IChatNotifier chatNotifier)
    {
        _db = db;
        _mediator = mediator;
        _chatNotifier = chatNotifier;
    }

    public async Task<int> Handle(AskLessonQuestionCommand request, CancellationToken cancellationToken)
    {
        var lesson = await LessonQuestionAccess.RequireLessonAccessAsync(
            _db, request.LessonId, request.StudentId, request.TeacherId, request.IsPrivilegedStaff, cancellationToken);

        var question = new LessonQuestion
        {
            LessonId = request.LessonId,
            CourseId = lesson.CourseId,
            UserId = request.UserId,
            Body = request.Body.Trim(),
        };

        _db.LessonQuestions.Add(question);
        await _db.SaveChangesAsync(cancellationToken);

        var asker = await _db.Users.FirstAsync(u => u.Id == request.UserId, cancellationToken);

        // نبلّغ المدرس المالك بس لو مش هو نفسه اللي سأل (زيارة/مراجعة المدرس لمادته)
        var courseWithTeacher = await _db.Courses
            .Where(c => c.Id == lesson.CourseId)
            .Select(c => new { c.TeacherId, TeacherUserId = c.Teacher.UserId })
            .FirstAsync(cancellationToken);

        if (courseWithTeacher.TeacherId != request.TeacherId)
        {
            await _mediator.Send(new SendNotificationCommand(
                new List<int> { courseWithTeacher.TeacherUserId },
                "سؤال جديد على درس",
                $"سؤال جديد على درس \"{lesson.Title}\": {question.Body}",
                NotificationChannel.Email), cancellationToken);
        }

        // بث فوري لكل المنضمين لنقاش الدرس ده دلوقتي (زي الطلاب اللي فاتحين نفس الدرس)
        await _chatNotifier.NotifyLessonDiscussionAsync(request.LessonId, "newQuestion", new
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
