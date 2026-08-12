using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.LessonQuestions.Common;
using MonsaEdu.Application.Features.Notifications.Commands.SendNotification;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.LessonQuestions.Commands.ReplyToLessonQuestion;

public record ReplyToLessonQuestionCommand(
    int QuestionId, int UserId, int? StudentId, int? TeacherId, bool IsPrivilegedStaff, string Body) : IRequest<int>;

public class ReplyToLessonQuestionCommandValidator : AbstractValidator<ReplyToLessonQuestionCommand>
{
    public ReplyToLessonQuestionCommandValidator()
    {
        RuleFor(x => x.Body).NotEmpty().MaximumLength(2000);
    }
}

public class ReplyToLessonQuestionCommandHandler : IRequestHandler<ReplyToLessonQuestionCommand, int>
{
    private readonly IApplicationDbContext _db;
    private readonly ISender _mediator;
    private readonly IChatNotifier _chatNotifier;

    public ReplyToLessonQuestionCommandHandler(IApplicationDbContext db, ISender mediator, IChatNotifier chatNotifier)
    {
        _db = db;
        _mediator = mediator;
        _chatNotifier = chatNotifier;
    }

    public async Task<int> Handle(ReplyToLessonQuestionCommand request, CancellationToken cancellationToken)
    {
        var question = await _db.LessonQuestions
            .Include(q => q.Course)
            .Include(q => q.Lesson)
            .Include(q => q.Replies)
            .FirstOrDefaultAsync(q => q.Id == request.QuestionId, cancellationToken)
            ?? throw new NotFoundException(nameof(LessonQuestion), request.QuestionId);

        await LessonQuestionAccess.RequireQuestionParticipantAccessAsync(
            _db, question, request.StudentId, request.TeacherId, request.IsPrivilegedStaff, cancellationToken);

        var isOwningTeacher = request.TeacherId is not null && question.Course.TeacherId == request.TeacherId;

        var replier = await _db.Users.FirstAsync(u => u.Id == request.UserId, cancellationToken);

        var reply = new LessonQuestionReply
        {
            LessonQuestionId = question.Id,
            UserId = request.UserId,
            Body = request.Body.Trim(),
            IsFromTeacher = isOwningTeacher,
        };

        _db.LessonQuestionReplies.Add(reply);

        // رد المدرس المالك بيعتبر السؤال "اتجاوب" تلقائيًا - المدرس يقدر يرجّعه "غير محلول"
        // يدويًا بعدين لو محتاج (راجع ResolveLessonQuestionCommand)
        if (isOwningTeacher)
            question.IsResolved = true;

        await _db.SaveChangesAsync(cancellationToken);

        // نبلّغ كل المشاركين في الـ thread (صاحب السؤال + كل اللي ردّوا قبل كده) ما عدا اللي بيرد
        // دلوقتي نفسه - مش صاحب السؤال الأصلي بس زي الأول، عشان النقاش يبقى فعليًا بين الطلاب
        var participantUserIds = new HashSet<int>(question.Replies.Select(r => r.UserId)) { question.UserId };
        participantUserIds.Remove(request.UserId);

        if (participantUserIds.Count > 0)
        {
            var contextTitle = question.Lesson is not null ? $"درس \"{question.Lesson.Title}\"" : $"مادة \"{question.Course.Title}\"";
            await _mediator.Send(new SendNotificationCommand(
                participantUserIds.ToList(),
                "رد جديد على النقاش",
                $"فيه رد جديد على سؤال في {contextTitle}: {reply.Body}",
                NotificationChannel.Email), cancellationToken);
        }

        var payload = new
        {
            questionId = question.Id,
            id = reply.Id,
            userId = reply.UserId,
            userFullName = replier.FullName,
            userImageUrl = replier.ProfileImageUrl,
            isFromTeacher = reply.IsFromTeacher,
            body = reply.Body,
            createdAt = reply.CreatedAt,
            upvotesCount = 0,
            questionIsResolved = question.IsResolved,
        };

        if (question.LessonId is not null)
            await _chatNotifier.NotifyLessonDiscussionAsync(question.LessonId.Value, "newReply", payload, cancellationToken);
        else
            await _chatNotifier.NotifyCourseDiscussionAsync(question.CourseId, "newReply", payload, cancellationToken);

        return reply.Id;
    }
}
