using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.LessonQuestions.Commands.DeleteLessonQuestion;

// حذف ناعم (LessonQuestion بينفّذ ISoftDeletable) - بيشيل السؤال وردوده كلها من العرض
// (راجع ملحوظة الحذف الناعم في ApplicationDbContext عن إن الفلتر مش بيتوارث تلقائيًا؛ هنا
// معمول له تعويض يدوي بحذف الردود صراحةً عشان محدش يشوفها معلّقة من غير سؤال ظاهر)
public record DeleteLessonQuestionCommand(int QuestionId, int UserId, int? TeacherId, bool IsPrivilegedStaff) : IRequest<Unit>;

public class DeleteLessonQuestionCommandHandler : IRequestHandler<DeleteLessonQuestionCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly IChatNotifier _chatNotifier;

    public DeleteLessonQuestionCommandHandler(IApplicationDbContext db, IChatNotifier chatNotifier)
    {
        _db = db;
        _chatNotifier = chatNotifier;
    }

    public async Task<Unit> Handle(DeleteLessonQuestionCommand request, CancellationToken cancellationToken)
    {
        var question = await _db.LessonQuestions
            .Include(q => q.Course)
            .Include(q => q.Replies)
            .FirstOrDefaultAsync(q => q.Id == request.QuestionId, cancellationToken)
            ?? throw new NotFoundException(nameof(LessonQuestion), request.QuestionId);

        var isOwningTeacher = request.TeacherId is not null && question.Course.TeacherId == request.TeacherId;
        var isAuthor = question.UserId == request.UserId;

        if (!isAuthor && !isOwningTeacher && !request.IsPrivilegedStaff)
            throw new ForbiddenAccessException();

        foreach (var reply in question.Replies)
            _db.LessonQuestionReplies.Remove(reply);

        var lessonId = question.LessonId;
        var courseId = question.CourseId;
        var questionId = question.Id;

        _db.LessonQuestions.Remove(question);
        await _db.SaveChangesAsync(cancellationToken);

        var payload = new { questionId };
        if (lessonId is not null)
            await _chatNotifier.NotifyLessonDiscussionAsync(lessonId.Value, "questionDeleted", payload, cancellationToken);
        else
            await _chatNotifier.NotifyCourseDiscussionAsync(courseId, "questionDeleted", payload, cancellationToken);

        return Unit.Value;
    }
}
