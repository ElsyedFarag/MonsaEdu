using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Notifications.Commands.SendNotification;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Exams.Commands.GradeEssayAnswer;

// تصحيح يدوي من المدرس للأسئلة المقالية / رفع الصورة / الترتيب
public record GradeEssayAnswerCommand(int ExamAnswerId, int TeacherId, decimal ObtainedMarks, string? TeacherFeedback) : IRequest<Unit>;

public class GradeEssayAnswerCommandValidator : AbstractValidator<GradeEssayAnswerCommand>
{
    public GradeEssayAnswerCommandValidator()
    {
        RuleFor(x => x.ObtainedMarks).GreaterThanOrEqualTo(0);
    }
}

public class GradeEssayAnswerCommandHandler : IRequestHandler<GradeEssayAnswerCommand, Unit>
{
    // نفس قيم النقاط في SubmitExamAttemptCommandHandler بالظبط - هنا بنمنحها لو التصحيح اليدوي
    // هو اللي كمّل حالة المحاولة لـ Graded (مفيش تصحيح تلقائي فوري بسبب أسئلة مقالية/ترتيب/صورة)
    private const int ExamPassedPoints = 30;
    private const int PerfectScorePoints = 50;
    private const int DefaultPassingPercentage = 50;

    private readonly IApplicationDbContext _db;
    private readonly ISender _mediator;
    private readonly IGamificationService _gamification;

    public GradeEssayAnswerCommandHandler(IApplicationDbContext db, ISender mediator, IGamificationService gamification)
    {
        _db = db;
        _mediator = mediator;
        _gamification = gamification;
    }

    public async Task<Unit> Handle(GradeEssayAnswerCommand request, CancellationToken cancellationToken)
    {
        var answer = await _db.ExamAnswers
            .Include(a => a.ExamAttempt).ThenInclude(at => at.Exam).ThenInclude(e => e.ExamQuestions)
            .Include(a => a.ExamAttempt).ThenInclude(at => at.Student).ThenInclude(s => s.User)
            .FirstOrDefaultAsync(a => a.Id == request.ExamAnswerId, cancellationToken)
            ?? throw new NotFoundException("ExamAnswer", request.ExamAnswerId);

        if (answer.ExamAttempt.Exam.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        answer.ObtainedMarks = request.ObtainedMarks;
        answer.IsCorrect = request.ObtainedMarks > 0;
        answer.TeacherFeedback = request.TeacherFeedback;

        var attempt = answer.ExamAttempt;

        var allAnswers = await _db.ExamAnswers
            .Where(a => a.ExamAttemptId == attempt.Id)
            .ToListAsync(cancellationToken);

        var stillPending = allAnswers.Any(a => a.Id != answer.Id && a.ObtainedMarks == null);
        if (!stillPending)
        {
            attempt.Status = ExamAttemptStatus.Graded;
        }

        await _db.SaveChangesAsync(cancellationToken);

        var totalScore = allAnswers.Where(a => a.Id != answer.Id).Sum(a => a.ObtainedMarks ?? 0) + request.ObtainedMarks;
        attempt.TotalScore = totalScore;
        await _db.SaveChangesAsync(cancellationToken);

        if (!stillPending)
        {
            await _mediator.Send(new SendNotificationCommand(
                new List<int> { attempt.Student.User.Id },
                "تم تصحيح امتحانك",
                $"امتحان \"{attempt.Exam.Title}\" اتصحح بالكامل، درجتك النهائية: {totalScore}",
                NotificationChannel.Email), cancellationToken);

            if (attempt.Exam.TotalMarks is > 0)
            {
                var passed = totalScore >= attempt.Exam.TotalMarks.Value * (attempt.Exam.PassingPercentage ?? DefaultPassingPercentage) / 100m;
                if (passed)
                {
                    await _gamification.AwardPointsAsync(
                        attempt.StudentId, ExamPassedPoints, PointReason.ExamPassed,
                        nameof(MonsaEdu.Domain.Entities.ExamAttempt), attempt.Id, cancellationToken);

                    if (totalScore >= attempt.Exam.TotalMarks.Value)
                    {
                        await _gamification.AwardPointsAsync(
                            attempt.StudentId, PerfectScorePoints, PointReason.PerfectExamScore,
                            nameof(MonsaEdu.Domain.Entities.ExamAttempt), attempt.Id, cancellationToken);
                    }
                }
            }
        }

        return Unit.Value;
    }
}
