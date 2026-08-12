using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Features.Exams.Commands.SubmitExamAttempt;
using MonsaEdu.Application.Tests.Common;
using MonsaEdu.Domain.Enums;
using Xunit;

namespace MonsaEdu.Application.Tests.Exams;

public class SubmitExamAttemptCommandHandlerTests
{
    // ملحوظة: كل امتحانات الاختبار دي فيها سؤال MCQ (5 درجات) + سؤال مقالي (10 درجات) -
    // زي أي امتحان حقيقي مختلط. "الأسئلة الموضوعية فقط" في بعض الاختبارات تحت معناها إن
    // الطالب اختار ميجاوبش على السؤال المقالي خالص، مش إن الامتحان نفسه ماعندوش سؤال مقالي.

    [Fact]
    public async Task Submit_WhenStudentSkipsTheEssayQuestion_AutoGradesAndMarksFullyGraded()
    {
        using var db = TestDbContextFactory.Create();
        var gamification = new FakeGamificationService();
        var (_, attempt, mcq, _) = await ExamTestDataBuilder.SeedExamWithMcqAndEssayAsync(db);

        var handler = new SubmitExamAttemptCommandHandler(db, gamification);
        var command = new SubmitExamAttemptCommand(
            attempt.Id,
            ExamTestDataBuilder.StudentId,
            new List<AnswerInput> { new(mcq.Id, mcq.Choices.First(c => c.IsCorrect).Id, null, null) });

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.FullyGraded);
        Assert.Equal(5m, result.TotalScore);

        var updatedAttempt = db.ExamAttempts.Single(a => a.Id == attempt.Id);
        Assert.Equal(ExamAttemptStatus.Graded, updatedAttempt.Status);
    }

    [Fact]
    public async Task Submit_WithEssayAnswerIncluded_LeavesAttemptPendingManualGrading()
    {
        using var db = TestDbContextFactory.Create();
        var gamification = new FakeGamificationService();
        var (_, attempt, mcq, essay) = await ExamTestDataBuilder.SeedExamWithMcqAndEssayAsync(db);

        var handler = new SubmitExamAttemptCommandHandler(db, gamification);
        var command = new SubmitExamAttemptCommand(
            attempt.Id,
            ExamTestDataBuilder.StudentId,
            new List<AnswerInput>
            {
                new(mcq.Id, mcq.Choices.First(c => c.IsCorrect).Id, null, null),
                new(essay.Id, null, "إجابة مقالية حرة", null),
            });

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.False(result.FullyGraded);
        var updatedAttempt = db.ExamAttempts.Single(a => a.Id == attempt.Id);
        Assert.Equal(ExamAttemptStatus.Submitted, updatedAttempt.Status);

        // مفيش نقاط تحفيز اتمنحت لسه لأن التصحيح لسه مش مكتمل (راجع GradeEssayAnswerCommandHandler)
        Assert.Empty(gamification.AwardedPoints);
    }

    [Fact]
    public async Task Submit_WithWrongMcqAnswer_GivesZeroMarksForThatQuestion()
    {
        using var db = TestDbContextFactory.Create();
        var gamification = new FakeGamificationService();
        var (_, attempt, mcq, _) = await ExamTestDataBuilder.SeedExamWithMcqAndEssayAsync(db);
        var wrongChoiceId = mcq.Choices.First(c => !c.IsCorrect).Id;

        var handler = new SubmitExamAttemptCommandHandler(db, gamification);
        var command = new SubmitExamAttemptCommand(
            attempt.Id, ExamTestDataBuilder.StudentId,
            new List<AnswerInput> { new(mcq.Id, wrongChoiceId, null, null) });

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(0m, result.TotalScore);
        // مفيش نقاط تحفيز لأنه رسب (أقل من نسبة النجاح 50%)
        Assert.Empty(gamification.AwardedPoints);
    }

    [Fact]
    public async Task Submit_DuplicateAnswersForSameQuestion_OnlyTheLastOneCounts()
    {
        using var db = TestDbContextFactory.Create();
        var gamification = new FakeGamificationService();
        var (_, attempt, mcq, _) = await ExamTestDataBuilder.SeedExamWithMcqAndEssayAsync(db);
        var correctChoiceId = mcq.Choices.First(c => c.IsCorrect).Id;
        var wrongChoiceId = mcq.Choices.First(c => !c.IsCorrect).Id;

        var handler = new SubmitExamAttemptCommandHandler(db, gamification);
        // الطالب بعت إجابتين لنفس السؤال - المفروض ناخد آخر واحدة بس (الصحيحة) ومنضاعفش الدرجة
        var command = new SubmitExamAttemptCommand(
            attempt.Id, ExamTestDataBuilder.StudentId,
            new List<AnswerInput>
            {
                new(mcq.Id, wrongChoiceId, null, null),
                new(mcq.Id, correctChoiceId, null, null),
            });

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(5m, result.TotalScore);
        Assert.Single(db.ExamAnswers.Where(a => a.ExamAttemptId == attempt.Id));
    }

    [Fact]
    public async Task Submit_AfterDeadlinePassed_ThrowsConflictException()
    {
        using var db = TestDbContextFactory.Create();
        var gamification = new FakeGamificationService();
        // الامتحان بدأ من ساعتين ومدته 60 دقيقة بس -> انتهى وقته
        var (_, attempt, mcq, _) = await ExamTestDataBuilder.SeedExamWithMcqAndEssayAsync(
            db, startedAt: DateTime.UtcNow.AddHours(-2), durationMinutes: 60);

        var handler = new SubmitExamAttemptCommandHandler(db, gamification);
        var command = new SubmitExamAttemptCommand(
            attempt.Id, ExamTestDataBuilder.StudentId,
            new List<AnswerInput> { new(mcq.Id, mcq.Choices.First(c => c.IsCorrect).Id, null, null) });

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Submit_ByDifferentStudentThanAttemptOwner_ThrowsForbidden()
    {
        using var db = TestDbContextFactory.Create();
        var gamification = new FakeGamificationService();
        var (_, attempt, mcq, _) = await ExamTestDataBuilder.SeedExamWithMcqAndEssayAsync(db);

        var handler = new SubmitExamAttemptCommandHandler(db, gamification);
        var command = new SubmitExamAttemptCommand(
            attempt.Id, ExamTestDataBuilder.StudentId + 999,
            new List<AnswerInput> { new(mcq.Id, mcq.Choices.First(c => c.IsCorrect).Id, null, null) });

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Submit_WhenAttemptAlreadySubmitted_ThrowsConflict()
    {
        using var db = TestDbContextFactory.Create();
        var gamification = new FakeGamificationService();
        var (_, attempt, mcq, _) = await ExamTestDataBuilder.SeedExamWithMcqAndEssayAsync(db);
        attempt.Status = ExamAttemptStatus.Graded;
        await db.SaveChangesAsync();

        var handler = new SubmitExamAttemptCommandHandler(db, gamification);
        var command = new SubmitExamAttemptCommand(
            attempt.Id, ExamTestDataBuilder.StudentId,
            new List<AnswerInput> { new(mcq.Id, mcq.Choices.First(c => c.IsCorrect).Id, null, null) });

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public async Task Submit_OrderQuestionWithCorrectSequence_AutoGradesFullMarksAndFullyGraded()
    {
        using var db = TestDbContextFactory.Create();
        var gamification = new FakeGamificationService();
        var (_, attempt, orderQuestion) = await ExamTestDataBuilder.SeedExamWithOrderQuestionAsync(db);
        var correctOrder = orderQuestion.Choices.OrderBy(c => c.OrderIndex).Select(c => c.Id).ToList();

        var handler = new SubmitExamAttemptCommandHandler(db, gamification);
        var command = new SubmitExamAttemptCommand(
            attempt.Id, ExamTestDataBuilder.StudentId,
            new List<AnswerInput> { new(orderQuestion.Id, null, null, null, correctOrder) });

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.True(result.FullyGraded);
        Assert.Equal(8m, result.TotalScore);

        var savedAnswer = db.ExamAnswers.Single(a => a.ExamAttemptId == attempt.Id);
        Assert.True(savedAnswer.IsCorrect);
    }

    [Fact]
    public async Task Submit_OrderQuestionWithPartiallyCorrectSequence_AwardsProportionalMarks()
    {
        using var db = TestDbContextFactory.Create();
        var gamification = new FakeGamificationService();
        var (_, attempt, orderQuestion) = await ExamTestDataBuilder.SeedExamWithOrderQuestionAsync(db);
        var correctOrder = orderQuestion.Choices.OrderBy(c => c.OrderIndex).Select(c => c.Id).ToList();
        // بنسيب أول عنصرين في مكانهم الصح وبنبدّل آخر اتنين - يعني نصف العناصر (2 من 4) في المكان الصح
        var partiallyCorrectOrder = new List<int> { correctOrder[0], correctOrder[1], correctOrder[3], correctOrder[2] };

        var handler = new SubmitExamAttemptCommandHandler(db, gamification);
        var command = new SubmitExamAttemptCommand(
            attempt.Id, ExamTestDataBuilder.StudentId,
            new List<AnswerInput> { new(orderQuestion.Id, null, null, null, partiallyCorrectOrder) });

        var result = await handler.Handle(command, CancellationToken.None);

        // درجة جزئية: 2 من 4 عناصر في مكانهم الصح -> نص الدرجة (8 * 2/4 = 4)، والسؤال مش "صح بالكامل"
        Assert.True(result.FullyGraded);
        Assert.Equal(4m, result.TotalScore);

        var savedAnswer = db.ExamAnswers.Single(a => a.ExamAttemptId == attempt.Id);
        Assert.False(savedAnswer.IsCorrect);
        Assert.Equal(4m, savedAnswer.ObtainedMarks);
    }

    [Fact]
    public async Task Submit_OrderQuestionWithWrongSequence_GivesZeroMarksButStillAutoGraded()
    {
        using var db = TestDbContextFactory.Create();
        var gamification = new FakeGamificationService();
        var (_, attempt, orderQuestion) = await ExamTestDataBuilder.SeedExamWithOrderQuestionAsync(db);
        // نفس العناصر بس بترتيب معكوس - غلط
        var wrongOrder = orderQuestion.Choices.OrderByDescending(c => c.OrderIndex).Select(c => c.Id).ToList();

        var handler = new SubmitExamAttemptCommandHandler(db, gamification);
        var command = new SubmitExamAttemptCommand(
            attempt.Id, ExamTestDataBuilder.StudentId,
            new List<AnswerInput> { new(orderQuestion.Id, null, null, null, wrongOrder) });

        var result = await handler.Handle(command, CancellationToken.None);

        // سؤال الترتيب بيتصحح تلقائي زي أي سؤال موضوعي تاني - مفيش تصحيح يدوي معلّق حتى لو غلط
        Assert.True(result.FullyGraded);
        Assert.Equal(0m, result.TotalScore);

        var savedAnswer = db.ExamAnswers.Single(a => a.ExamAttemptId == attempt.Id);
        Assert.False(savedAnswer.IsCorrect);
    }
}
