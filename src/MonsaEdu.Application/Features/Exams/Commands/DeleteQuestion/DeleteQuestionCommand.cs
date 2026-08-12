using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Exams.Commands.DeleteQuestion;

public record DeleteQuestionCommand(int QuestionId, int TeacherId) : IRequest<Unit>;

public class DeleteQuestionCommandHandler : IRequestHandler<DeleteQuestionCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public DeleteQuestionCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(DeleteQuestionCommand request, CancellationToken cancellationToken)
    {
        var question = await _db.QuestionBank.FirstOrDefaultAsync(q => q.Id == request.QuestionId, cancellationToken)
            ?? throw new NotFoundException(nameof(QuestionBank), request.QuestionId);

        if (question.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        var isUsed = await _db.Exams.AnyAsync(e => e.ExamQuestions.Any(eq => eq.QuestionId == request.QuestionId), cancellationToken)
            || await _db.ExamAnswers.AnyAsync(a => a.QuestionId == request.QuestionId, cancellationToken);

        if (isUsed)
            throw new ConflictException("السؤال ده اتستخدم في امتحان بالفعل، مينفعش يتحذف عشان محتفظين بسجل الامتحانات القديمة سليم.");

        _db.QuestionBank.Remove(question);
        await _db.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
