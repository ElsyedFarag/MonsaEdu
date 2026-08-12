using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.LessonQuestions.Commands.DeleteLessonQuestionReply;

public record DeleteLessonQuestionReplyCommand(int ReplyId, int UserId, int? TeacherId, bool IsPrivilegedStaff) : IRequest<Unit>;

public class DeleteLessonQuestionReplyCommandHandler : IRequestHandler<DeleteLessonQuestionReplyCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly IChatNotifier _chatNotifier;

    public DeleteLessonQuestionReplyCommandHandler(IApplicationDbContext db, IChatNotifier chatNotifier)
    {
        _db = db;
        _chatNotifier = chatNotifier;
    }

    public async Task<Unit> Handle(DeleteLessonQuestionReplyCommand request, CancellationToken cancellationToken)
    {
        var reply = await _db.LessonQuestionReplies
            .Include(r => r.LessonQuestion).ThenInclude(q => q.Course)
            .FirstOrDefaultAsync(r => r.Id == request.ReplyId, cancellationToken)
            ?? throw new NotFoundException(nameof(LessonQuestionReply), request.ReplyId);

        var isOwningTeacher = request.TeacherId is not null && reply.LessonQuestion.Course.TeacherId == request.TeacherId;
        var isAuthor = reply.UserId == request.UserId;

        if (!isAuthor && !isOwningTeacher && !request.IsPrivilegedStaff)
            throw new ForbiddenAccessException();

        var lessonId = reply.LessonQuestion.LessonId;
        var courseId = reply.LessonQuestion.CourseId;
        var questionId = reply.LessonQuestion.Id;
        var replyId = reply.Id;

        _db.LessonQuestionReplies.Remove(reply);
        await _db.SaveChangesAsync(cancellationToken);

        var payload = new { questionId, replyId };
        if (lessonId is not null)
            await _chatNotifier.NotifyLessonDiscussionAsync(lessonId.Value, "replyDeleted", payload, cancellationToken);
        else
            await _chatNotifier.NotifyCourseDiscussionAsync(courseId, "replyDeleted", payload, cancellationToken);

        return Unit.Value;
    }
}
