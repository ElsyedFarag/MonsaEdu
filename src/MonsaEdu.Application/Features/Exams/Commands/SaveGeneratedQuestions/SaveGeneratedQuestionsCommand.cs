using MediatR;
using FluentValidation;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Exams.Commands.SaveGeneratedQuestions;

// حفظ الأسئلة اللي المدرس راجعها ووافق عليها (وممكن يكون عدّل نصها/اختياراتها) من نتيجة
// GenerateExamQuestionsCommand في بنك الأسئلة بتاعه - نفس بالظبط اللي CreateQuestionCommand
// بيعمله لسؤال واحد، لكن هنا لمجموعة أسئلة دفعة واحدة توفيرًا لعدد الطلبات
public record SaveGeneratedQuestionsCommand(int TeacherId, int SubjectId, List<SaveGeneratedQuestionInput> Questions) : IRequest<List<int>>;

public record SaveGeneratedQuestionInput(string QuestionText, QuestionType QuestionType, decimal Marks, DifficultyLevel Difficulty, List<SaveGeneratedChoiceInput> Choices);

public record SaveGeneratedChoiceInput(string ChoiceText, bool IsCorrect);

public class SaveGeneratedQuestionsCommandValidator : AbstractValidator<SaveGeneratedQuestionsCommand>
{
    public SaveGeneratedQuestionsCommandValidator()
    {
        RuleFor(x => x.Questions).NotEmpty();
        RuleForEach(x => x.Questions).ChildRules(q =>
        {
            q.RuleFor(x => x.QuestionText).NotEmpty();
            q.RuleFor(x => x.Marks).GreaterThan(0);
            q.RuleFor(x => x.Choices)
                .Must(c => c.Count >= 2 && c.Count(ch => ch.IsCorrect) == 1)
                .WithMessage("كل سؤال لازم له اختياران على الأقل وإجابة صحيحة واحدة بالظبط.");
        });
    }
}

public class SaveGeneratedQuestionsCommandHandler : IRequestHandler<SaveGeneratedQuestionsCommand, List<int>>
{
    private readonly IApplicationDbContext _db;

    public SaveGeneratedQuestionsCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<int>> Handle(SaveGeneratedQuestionsCommand request, CancellationToken cancellationToken)
    {
        var created = new List<QuestionBank>();

        foreach (var q in request.Questions)
        {
            var question = new QuestionBank
            {
                TeacherId = request.TeacherId,
                SubjectId = request.SubjectId,
                QuestionText = q.QuestionText,
                QuestionType = q.QuestionType,
                Marks = q.Marks,
                Difficulty = q.Difficulty,
            };

            var order = 0;
            foreach (var c in q.Choices)
            {
                question.Choices.Add(new QuestionChoice { ChoiceText = c.ChoiceText, IsCorrect = c.IsCorrect, OrderIndex = order++ });
            }

            created.Add(question);
            _db.QuestionBank.Add(question);
        }

        await _db.SaveChangesAsync(cancellationToken);

        return created.Select(q => q.Id).ToList();
    }
}
