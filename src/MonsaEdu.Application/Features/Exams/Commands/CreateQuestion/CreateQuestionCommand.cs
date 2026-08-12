using MediatR;
using FluentValidation;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Exams.Commands.CreateQuestion;

// إضافة سؤال لبنك الأسئلة الخاص بالمدرس (قابل لإعادة الاستخدام في أكثر من امتحان)
public record QuestionChoiceInput(string ChoiceText, bool IsCorrect);

public record CreateQuestionCommand(
    int TeacherId,
    int SubjectId,
    string QuestionText,
    QuestionType QuestionType,
    decimal Marks,
    DifficultyLevel Difficulty,
    List<QuestionChoiceInput>? Choices
) : IRequest<int>;

public class CreateQuestionCommandValidator : AbstractValidator<CreateQuestionCommand>
{
    public CreateQuestionCommandValidator()
    {
        RuleFor(x => x.QuestionText).NotEmpty();
        RuleFor(x => x.Marks).GreaterThan(0);
        RuleFor(x => x.Choices)
            .Must(c => c != null && c.Count >= 2 && c.Any(x => x.IsCorrect))
            .When(x => x.QuestionType is QuestionType.MCQ or QuestionType.TrueFalse)
            .WithMessage("أسئلة الاختيار من متعدد وصح/خطأ لازم لها اختياران على الأقل وإجابة صحيحة واحدة.");

        RuleFor(x => x.Choices)
            .Must(c => c != null && c.Count == 1 && c[0].IsCorrect)
            .When(x => x.QuestionType == QuestionType.Fill)
            .WithMessage("سؤال إكمال الفراغ لازم يكون له إجابة نموذجية واحدة محفوظة عشان يتصحح تلقائيًا.");

        // سؤال الترتيب: العناصر بتتخزن كـ Choices عادية، والترتيب الصحيح هو ترتيب إدخالها
        // (OrderIndex بيتحدد تلقائيًا بترتيب الإرسال في الـ Handler) - ده اللي بيسمح بتصحيح
        // تلقائي بمطابقة الترتيب في SubmitExamAttemptCommandHandler بدل التصحيح اليدوي القديم.
        RuleFor(x => x.Choices)
            .Must(c => c != null && c.Count >= 2)
            .When(x => x.QuestionType == QuestionType.Order)
            .WithMessage("سؤال الترتيب لازم يكون له عنصران على الأقل بالترتيب الصحيح.");
    }
}

public class CreateQuestionCommandHandler : IRequestHandler<CreateQuestionCommand, int>
{
    private readonly IApplicationDbContext _db;

    public CreateQuestionCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(CreateQuestionCommand request, CancellationToken cancellationToken)
    {
        var question = new QuestionBank
        {
            TeacherId = request.TeacherId,
            SubjectId = request.SubjectId,
            QuestionText = request.QuestionText,
            QuestionType = request.QuestionType,
            Marks = request.Marks,
            Difficulty = request.Difficulty
        };

        if (request.Choices is not null)
        {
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

        _db.QuestionBank.Add(question);
        await _db.SaveChangesAsync(cancellationToken);

        return question.Id;
    }
}
