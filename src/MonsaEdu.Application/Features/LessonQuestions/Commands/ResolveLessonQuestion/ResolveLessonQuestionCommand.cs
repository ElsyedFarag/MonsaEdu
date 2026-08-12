using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.LessonQuestions.Commands.ResolveLessonQuestion;

public record ResolveLessonQuestionCommand(int QuestionId, int? TeacherId, bool IsPrivilegedStaff, bool IsResolved) : IRequest<Unit>;

public class ResolveLessonQuestionCommandHandler : IRequestHandler<ResolveLessonQuestionCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly IChatNotifier _chatNotifier;

    public ResolveLessonQuestionCommandHandler(IApplicationDbContext db, IChatNotifier chatNotifier)
    {
        _db = db;
        _chatNotifier = chatNotifier;
    }

    public async Task<Unit> Handle(ResolveLessonQuestionCommand request, CancellationToken cancellationToken)
    {
        var question = await _db.LessonQuestions
            .Include(q => q.Course)
            .FirstOrDefaultAsync(q => q.Id == request.QuestionId, cancellationToken)
            ?? throw new NotFoundException(nameof(LessonQuestion), request.QuestionId);

        var isOwningTeacher = request.TeacherId is not null && question.Course.TeacherId == request.TeacherId;
        if (!isOwningTeacher && !request.IsPrivilegedStaff)
            throw new ForbiddenAccessException();

        question.IsResolved = request.IsResolved;
        await _db.SaveChangesAsync(cancellationToken);

        var payload = new { questionId = question.Id, isResolved = question.IsResolved };
        if (question.LessonId is not null)
            await _chatNotifier.NotifyLessonDiscussionAsync(question.LessonId.Value, "questionResolved", payload, cancellationToken);
        else
            await _chatNotifier.NotifyCourseDiscussionAsync(question.CourseId, "questionResolved", payload, cancellationToken);

        return Unit.Value;
    }
}
