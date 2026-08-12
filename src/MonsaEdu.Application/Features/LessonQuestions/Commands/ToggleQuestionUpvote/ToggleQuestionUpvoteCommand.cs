using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.LessonQuestions.Common;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.LessonQuestions.Commands.ToggleQuestionUpvote;

// تبديل حالة التصويت "مفيد" على سؤال - لو المستخدم صوّت قبل كده بيتشال تصويته، غير كده بيتسجّل
public record ToggleQuestionUpvoteCommand(
    int QuestionId, int UserId, int? StudentId, int? TeacherId, bool IsPrivilegedStaff) : IRequest<ToggleUpvoteResultDto>;

public record ToggleUpvoteResultDto(int UpvotesCount, bool IsUpvotedByMe);

public class ToggleQuestionUpvoteCommandHandler : IRequestHandler<ToggleQuestionUpvoteCommand, ToggleUpvoteResultDto>
{
    private readonly IApplicationDbContext _db;
    private readonly IChatNotifier _chatNotifier;

    public ToggleQuestionUpvoteCommandHandler(IApplicationDbContext db, IChatNotifier chatNotifier)
    {
        _db = db;
        _chatNotifier = chatNotifier;
    }

    public async Task<ToggleUpvoteResultDto> Handle(ToggleQuestionUpvoteCommand request, CancellationToken cancellationToken)
    {
        var question = await _db.LessonQuestions
            .FirstOrDefaultAsync(q => q.Id == request.QuestionId, cancellationToken)
            ?? throw new NotFoundException(nameof(LessonQuestion), request.QuestionId);

        await LessonQuestionAccess.RequireQuestionParticipantAccessAsync(
            _db, question, request.StudentId, request.TeacherId, request.IsPrivilegedStaff, cancellationToken);

        var existingVote = await _db.LessonQuestionUpvotes
            .FirstOrDefaultAsync(v => v.LessonQuestionId == request.QuestionId && v.UserId == request.UserId, cancellationToken);

        bool isUpvotedByMe;
        if (existingVote is not null)
        {
            _db.LessonQuestionUpvotes.Remove(existingVote);
            isUpvotedByMe = false;
        }
        else
        {
            _db.LessonQuestionUpvotes.Add(new LessonQuestionUpvote { LessonQuestionId = request.QuestionId, UserId = request.UserId });
            isUpvotedByMe = true;
        }

        await _db.SaveChangesAsync(cancellationToken);

        var upvotesCount = await _db.LessonQuestionUpvotes.CountAsync(v => v.LessonQuestionId == request.QuestionId, cancellationToken);

        var payload = new { questionId = question.Id, upvotesCount };
        if (question.LessonId is not null)
            await _chatNotifier.NotifyLessonDiscussionAsync(question.LessonId.Value, "questionUpvoted", payload, cancellationToken);
        else
            await _chatNotifier.NotifyCourseDiscussionAsync(question.CourseId, "questionUpvoted", payload, cancellationToken);

        return new ToggleUpvoteResultDto(upvotesCount, isUpvotedByMe);
    }
}
