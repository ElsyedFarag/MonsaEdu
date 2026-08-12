using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Exams.Commands.SubmitExamAttempt;

// OrderedChoiceIds: خاص بسؤال الترتيب (Order) بس - قائمة معرّفات الـ Choices بالترتيب اللي
// الطالب رتّبها بيه (نفس الـ Choice Ids اللي استلمها من StartExamAttempt، معاد ترتيبها)
public record AnswerInput(int QuestionId, int? SelectedChoiceId, string? AnswerText, string? UploadedFileUrl, List<int>? OrderedChoiceIds = null);

public record SubmitExamAttemptCommand(int AttemptId, int StudentId, List<AnswerInput> Answers) : IRequest<SubmitExamAttemptResult>;

public record SubmitExamAttemptResult(decimal TotalScore, decimal MaxPossibleScore, bool FullyGraded);

public class SubmitExamAttemptCommandValidator : AbstractValidator<SubmitExamAttemptCommand>
{
    public SubmitExamAttemptCommandValidator()
    {
        RuleFor(x => x.AttemptId).GreaterThan(0);
        RuleFor(x => x.Answers).NotEmpty();
    }
}

// يطبق "تصحيح تلقائي للأسئلة الموضوعية، وتصحيح يدوي للمقالية" كما هو مطلوب في الوثيقة
public class SubmitExamAttemptCommandHandler : IRequestHandler<SubmitExamAttemptCommand, SubmitExamAttemptResult>
{
    // نقاط تحفيز عند النجاح في امتحان + مكافأة إضافية للدرجة الكاملة - راجع GamificationService
    private const int ExamPassedPoints = 30;
    private const int PerfectScorePoints = 50;
    private const int DefaultPassingPercentage = 50; // نفس الافتراضي المستخدم في GetDashboardStatsQuery

    private readonly IApplicationDbContext _db;
    private readonly IGamificationService _gamification;

    public SubmitExamAttemptCommandHandler(IApplicationDbContext db, IGamificationService gamification)
    {
        _db = db;
        _gamification = gamification;
    }

    public async Task<SubmitExamAttemptResult> Handle(SubmitExamAttemptCommand request, CancellationToken cancellationToken)
    {
        var attempt = await _db.ExamAttempts
            .Include(a => a.Exam).ThenInclude(e => e.ExamQuestions)
            .FirstOrDefaultAsync(a => a.Id == request.AttemptId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamAttempt), request.AttemptId);

        if (attempt.StudentId != request.StudentId)
            throw new ForbiddenAccessException();

        if (attempt.Status != ExamAttemptStatus.InProgress)
            throw new ConflictException("تم تسليم هذا الامتحان بالفعل.");

        // بنتحقق من الوقت من جانب السيرفر (مش بس مؤقت الواجهة) عشان محدش يقدر يسيب الامتحان مفتوح
        // ساعات ويدوّر على الإجابات. بنسمح بمهلة سماح بسيطة (دقيقتين) لتغطية تأخير الشبكة الطبيعي فقط
        var deadline = attempt.StartedAt.AddMinutes(attempt.Exam.DurationMinutes).AddMinutes(2);
        if (DateTime.UtcNow > deadline)
            throw new ConflictException("انتهى الوقت المخصص لهذا الامتحان، لا يمكن تسليم الإجابات بعد الآن.");

        // لازم يكون اشتراك الطالب لسه فعّال وقت التسليم كمان (مش بس وقت البدء) - لو اتلغى/انتهى
        // في الأثناء (استرجاع دفعة من الإدارة مثلًا) منسمحش بتسليم امتحان لمادة معندوش وصول ليها فعليًا
        var now = DateTime.UtcNow;
        var stillSubscribed = await _db.Subscriptions.AnyAsync(s =>
            s.StudentId == request.StudentId &&
            s.CourseId == attempt.Exam.CourseId &&
            s.Status == SubscriptionStatus.Active &&
            s.StartDate <= now && s.EndDate >= now, cancellationToken);
        if (!stillSubscribed)
            throw new ForbiddenAccessException();

        var examMarksByQuestion = attempt.Exam.ExamQuestions.ToDictionary(eq => eq.QuestionId, eq => eq.Marks);

        // 🔒 حماية من التلاعب بالدرجة: بنقبل بس إجابات لأسئلة تابعة فعليًا لهذا الامتحان تحديدًا
        // (مش أي QuestionId في بنك الأسئلة يبعته الطالب)، وبنستبعد أي تكرار لنفس السؤال (بناخد آخر
        // إجابة بعتها الطالب لكل سؤال بس) عشان محدش يضاعف درجته ببعت نفس السؤال أكتر من مرة
        var dedupedAnswers = request.Answers
            .Where(a => examMarksByQuestion.ContainsKey(a.QuestionId))
            .GroupBy(a => a.QuestionId)
            .Select(g => g.Last())
            .ToList();

        var questionIds = dedupedAnswers.Select(a => a.QuestionId).ToList();
        var questions = await _db.QuestionBank
            .Include(q => q.Choices)
            .Where(q => questionIds.Contains(q.Id))
            .ToDictionaryAsync(q => q.Id, cancellationToken);

        bool anyPendingManualGrading = false;

        foreach (var input in dedupedAnswers)
        {
            if (!questions.TryGetValue(input.QuestionId, out var question)) continue;
            var marks = examMarksByQuestion[input.QuestionId];

            var answer = new ExamAnswer
            {
                ExamAttemptId = attempt.Id,
                QuestionId = input.QuestionId,
                SelectedChoiceId = input.SelectedChoiceId,
                AnswerText = input.AnswerText,
                UploadedFileUrl = input.UploadedFileUrl
            };

            switch (question.QuestionType)
            {
                case QuestionType.MCQ:
                case QuestionType.TrueFalse:
                    var correctChoice = question.Choices.FirstOrDefault(c => c.IsCorrect);
                    var isCorrect = correctChoice is not null && input.SelectedChoiceId == correctChoice.Id;
                    answer.IsCorrect = isCorrect;
                    answer.ObtainedMarks = isCorrect ? marks : 0;
                    break;

                case QuestionType.Fill:
                    // تصحيح تلقائي بمطابقة نصية (بعد تجاهل المسافات وحالة الأحرف) لأبسط الحالات
                    var correctText = question.Choices.FirstOrDefault(c => c.IsCorrect)?.ChoiceText?.Trim();
                    var studentText = input.AnswerText?.Trim();
                    var matched = correctText is not null &&
                        string.Equals(correctText, studentText, StringComparison.OrdinalIgnoreCase);
                    answer.IsCorrect = matched;
                    answer.ObtainedMarks = matched ? marks : 0;
                    break;

                case QuestionType.Order:
                    // تصحيح تلقائي بدرجة جزئية: بنحسب عدد العناصر اللي الطالب حطها في نفس المكان
                    // بالظبط اللي المدرس حدده (مقارنة موضع بموضع)، مش تصحيح كل السؤال أو غلطه بالكامل -
                    // طالب رتّب 3 من 4 عناصر صح يفضل أعدل من طالب قلب الترتيب بالكامل. العناصر الصحيحة
                    // (Choices) مخزّنة بترتيب OrderIndex اللي المدرس حدده وقت الإنشاء.
                    var correctOrder = question.Choices.OrderBy(c => c.OrderIndex).Select(c => c.Id).ToList();
                    var studentOrder = input.OrderedChoiceIds ?? new List<int>();
                    var correctPositions = correctOrder
                        .Select((id, idx) => idx < studentOrder.Count && studentOrder[idx] == id ? 1 : 0)
                        .Sum();
                    var orderMatched = correctOrder.Count > 0 && correctPositions == correctOrder.Count;
                    answer.IsCorrect = orderMatched;
                    answer.ObtainedMarks = correctOrder.Count > 0
                        ? Math.Round(marks * correctPositions / correctOrder.Count, 2)
                        : 0;
                    // بنسجّل ترتيب الطالب كنص (JSON) في AnswerText عشان يظهر في نتيجة المحاولة/سجل
                    // المراجعة، حتى إنه اتصحح تلقائيًا ومفيش داعي لمراجعة يدوية منه
                    answer.AnswerText = System.Text.Json.JsonSerializer.Serialize(studentOrder);
                    break;

                case QuestionType.Essay:
                case QuestionType.ImageUpload:
                default:
                    // تحتاج تصحيح يدوي من المدرس
                    answer.ObtainedMarks = null;
                    answer.IsCorrect = null;
                    anyPendingManualGrading = true;
                    break;
            }

            _db.ExamAnswers.Add(answer);
        }

        attempt.SubmittedAt = DateTime.UtcNow;
        attempt.Status = anyPendingManualGrading ? ExamAttemptStatus.Submitted : ExamAttemptStatus.Graded;
        attempt.TotalScore = 0; // هيتحدث فعليًا بعد الحفظ عبر إعادة الحساب

        await _db.SaveChangesAsync(cancellationToken);

        var totalScore = await _db.ExamAnswers
            .Where(a => a.ExamAttemptId == attempt.Id)
            .SumAsync(a => a.ObtainedMarks ?? 0, cancellationToken);

        attempt.TotalScore = totalScore;
        await _db.SaveChangesAsync(cancellationToken);

        var maxScore = attempt.Exam.ExamQuestions.Sum(eq => eq.Marks);

        // منح نقاط التحفيز بس لو الامتحان اتصحح بالكامل فورًا (مفيش أسئلة مقالية/ترتيب/رفع صورة
        // معلّقة) - لو فيه تصحيح يدوي معلّق، النقاط بتتمنح بعدين من GradeEssayAnswerCommandHandler
        // لما المدرس يخلّص التصحيح ويكتمل Status=Graded
        if (!anyPendingManualGrading && attempt.Exam.TotalMarks is > 0)
        {
            await AwardExamPointsAsync(request.StudentId, attempt.Id, totalScore, attempt.Exam.TotalMarks.Value,
                attempt.Exam.PassingPercentage, cancellationToken);
        }

        return new SubmitExamAttemptResult(totalScore, maxScore, !anyPendingManualGrading);
    }

    private async Task AwardExamPointsAsync(
        int studentId, int attemptId, decimal totalScore, decimal totalMarks, int? passingPercentage, CancellationToken cancellationToken)
    {
        var passed = totalScore >= totalMarks * (passingPercentage ?? DefaultPassingPercentage) / 100m;
        if (!passed) return;

        await _gamification.AwardPointsAsync(
            studentId, ExamPassedPoints, PointReason.ExamPassed, nameof(ExamAttempt), attemptId, cancellationToken);

        if (totalScore >= totalMarks)
        {
            await _gamification.AwardPointsAsync(
                studentId, PerfectScorePoints, PointReason.PerfectExamScore, nameof(ExamAttempt), attemptId, cancellationToken);
        }
    }
}
