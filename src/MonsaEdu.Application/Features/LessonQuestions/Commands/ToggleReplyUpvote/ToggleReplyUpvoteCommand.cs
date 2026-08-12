using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.LessonQuestions.Common;
using MonsaEdu.Application.Features.LessonQuestions.Commands.ToggleQuestionUpvote;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.LessonQuestions.Commands.ToggleReplyUpvote;

public record ToggleReplyUpvoteCommand(
    int ReplyId, int UserId, int? StudentId, int? TeacherId, bool IsPrivilegedStaff) : IRequest<ToggleUpvoteResultDto>;

public class ToggleReplyUpvoteCommandHandler : IRequestHandler<ToggleReplyUpvoteCommand, ToggleUpvoteResultDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IChatNotifier _chatNotifier;

    public ToggleReplyUpvoteCommandHandler(IApplicationDbContext db, IChatNotifier chatNotifier)
    {
        _db = db;
        _chatNotifier = chatNotifier;
    }

    public async Task<ToggleUpvoteResultDto> Handle(ToggleReplyUpvoteCommand request, CancellationToken cancellationToken)
    {
        var reply = await _db.LessonQuestionReplies
            .Include(r => r.LessonQuestion)
            .FirstOrDefaultAsync(r => r.Id == request.ReplyId, cancellationToken)
            ?? throw new NotFoundException(nameof(LessonQuestionReply), request.ReplyId);

        await LessonQuestionAccess.RequireQuestionParticipantAccessAsync(
            _db, reply.LessonQuestion, request.StudentId, request.TeacherId, request.IsPrivilegedStaff, cancellationToken);

        var existingVote = await _db.LessonQuestionReplyUpvotes
            .FirstOrDefaultAsync(v => v.LessonQuestionReplyId == request.ReplyId && v.UserId == request.UserId, cancellationToken);

        bool isUpvotedByMe;
        if (existingVote is not null)
        {
            _db.LessonQuestionReplyUpvotes.Remove(existingVote);
            isUpvotedByMe = false;
        }
        else
        {
            _db.LessonQuestionReplyUpvotes.Add(new LessonQuestionReplyUpvote { LessonQuestionReplyId = request.ReplyId, UserId = request.UserId });
            isUpvotedByMe = true;
        }

        await _db.SaveChangesAsync(cancellationToken);

        var upvotesCount = await _db.LessonQuestionReplyUpvotes.CountAsync(v => v.LessonQuestionReplyId == request.ReplyId, cancellationToken);

        var payload = new { questionId = reply.LessonQuestionId, replyId = reply.Id, upvotesCount };
        if (reply.LessonQuestion.LessonId is not null)
            await _chatNotifier.NotifyLessonDiscussionAsync(reply.LessonQuestion.LessonId.Value, "replyUpvoted", payload, cancellationToken);
        else
            await _chatNotifier.NotifyCourseDiscussionAsync(reply.LessonQuestion.CourseId, "replyUpvoted", payload, cancellationToken);

        return new ToggleUpvoteResultDto(upvotesCount, isUpvotedByMe);
    }
}
