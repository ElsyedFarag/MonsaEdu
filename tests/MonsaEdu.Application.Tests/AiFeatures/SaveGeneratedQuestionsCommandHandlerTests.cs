using MonsaEdu.Application.Features.Exams.Commands.SaveGeneratedQuestions;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Enums;
using Xunit;

namespace MonsaEdu.Application.Tests.AiFeatures;

public class SaveGeneratedQuestionsCommandHandlerTests
{
    private const int TeacherId = 20;
    private const int SubjectId = 30;

    [Fact]
    public async Task Save_ValidQuestions_CreatesThemInQuestionBank()
    {
        using var db = TestDbContextFactory.Create();
        var handler = new SaveGeneratedQuestionsCommandHandler(db);

        var command = new SaveGeneratedQuestionsCommand(TeacherId, SubjectId, new List<SaveGeneratedQuestionInput>
        {
            new("سؤال 1؟", QuestionType.MCQ, 1m, DifficultyLevel.Easy, new List<SaveGeneratedChoiceInput>
            {
                new("أ", true), new("ب", false),
            }),
            new("سؤال 2؟", QuestionType.TrueFalse, 1m, DifficultyLevel.Medium, new List<SaveGeneratedChoiceInput>
            {
                new("صح", false), new("خطأ", true),
            }),
        });

        var createdIds = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(2, createdIds.Count);
        Assert.Equal(2, db.QuestionBank.Count());
        var first = db.QuestionBank.Single(q => q.QuestionText == "سؤال 1؟");
        Assert.Equal(TeacherId, first.TeacherId);
        Assert.Equal(SubjectId, first.SubjectId);
        Assert.Equal(2, first.Choices.Count);
        Assert.Single(first.Choices, c => c.IsCorrect);
    }

    [Fact]
    public void Validator_QuestionWithTwoCorrectChoices_FailsValidation()
    {
        var validator = new SaveGeneratedQuestionsCommandValidator();
        var command = new SaveGeneratedQuestionsCommand(TeacherId, SubjectId, new List<SaveGeneratedQuestionInput>
        {
            new("سؤال؟", QuestionType.MCQ, 1m, DifficultyLevel.Easy, new List<SaveGeneratedChoiceInput>
            {
                new("أ", true), new("ب", true),
            }),
        });

        var result = validator.Validate(command);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validator_QuestionWithOnlyOneChoice_FailsValidation()
    {
        var validator = new SaveGeneratedQuestionsCommandValidator();
        var command = new SaveGeneratedQuestionsCommand(TeacherId, SubjectId, new List<SaveGeneratedQuestionInput>
        {
            new("سؤال؟", QuestionType.MCQ, 1m, DifficultyLevel.Easy, new List<SaveGeneratedChoiceInput>
            {
                new("أ", true),
            }),
        });

        var result = validator.Validate(command);

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Validator_EmptyQuestionsList_FailsValidation()
    {
        var validator = new SaveGeneratedQuestionsCommandValidator();
        var command = new SaveGeneratedQuestionsCommand(TeacherId, SubjectId, new List<SaveGeneratedQuestionInput>());

        var result = validator.Validate(command);

        Assert.False(result.IsValid);
    }
}
