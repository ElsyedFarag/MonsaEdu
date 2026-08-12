using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Exams.Commands.CreateQuestion;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Exams.Commands.UpdateQuestion;

// تعديل سؤال موجود في بنك الأسئلة. ممنوع تعديل سؤال اتستخدم في امتحان فعلي قبل كده
// (سواء اتحط في امتحان أو حد جاوب عليه فعلاً) عشان محدش يقدر يغيّر محتوى امتحان بأثر رجعي
// بعد ما الطلاب أخدوه فعلًا - ده ممكن يبوّظ نتائجهم أو يبقى غير عادل.
public record UpdateQuestionCommand(
    int QuestionId,
    int TeacherId,
    string QuestionText,
    decimal Marks,
    DifficultyLevel Difficulty,
    List<QuestionChoiceInput>? Choices
) : IRequest<Unit>;

public class UpdateQuestionCommandValidator : AbstractValidator<UpdateQuestionCommand>
{
    public UpdateQuestionCommandValidator()
    {
        RuleFor(x => x.QuestionText).NotEmpty();
        RuleFor(x => x.Marks).GreaterThan(0);
    }
}

public class UpdateQuestionCommandHandler : IRequestHandler<UpdateQuestionCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public UpdateQuestionCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(UpdateQuestionCommand request, CancellationToken cancellationToken)
    {
        var question = await _db.QuestionBank
            .Include(q => q.Choices)
            .FirstOrDefaultAsync(q => q.Id == request.QuestionId, cancellationToken)
            ?? throw new NotFoundException(nameof(QuestionBank), request.QuestionId);

        if (question.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        var isUsed = await _db.Exams.AnyAsync(e => e.ExamQuestions.Any(eq => eq.QuestionId == request.QuestionId), cancellationToken)
            || await _db.ExamAnswers.AnyAsync(a => a.QuestionId == request.QuestionId, cancellationToken);

        if (isUsed)
            throw new ConflictException("السؤال ده اتستخدم في امتحان بالفعل، مينفعش تتعدّل عليه. تقدر تضيف سؤال جديد بدله.");

        // سؤال الترتيب لازم يفضل له عنصران على الأقل بالترتيب الصحيح عشان يتصحح تلقائيًا
        // (نفس شرط الإنشاء - النوع نفسه مينفعش يتغيّر عند التعديل فمفيش داعي نتحقق منه هنا)
        if (question.QuestionType == QuestionType.Order && (request.Choices is null || request.Choices.Count < 2))
        {
            throw new MonsaEdu.Application.Common.Exceptions.ValidationException(new[]
            {
                new FluentValidation.Results.ValidationFailure("Choices", "سؤال الترتيب لازم يكون له عنصران على الأقل بالترتيب الصحيح.")
            });
        }

        question.QuestionText = request.QuestionText;
        question.Marks = request.Marks;
        question.Difficulty = request.Difficulty;

        if (request.Choices is not null)
        {
            _db.QuestionChoices.RemoveRange(question.Choices);
            question.Choices.Clear();

            var order = 0;
            foreach (var c in request.Choices)
            {
                question.Choices.Add(new QuestionChoice
                {
                    ChoiceText = c.ChoiceText,
                    IsCorrect = c.IsCorrect,
                    OrderIndex = order++
                });
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
