using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Exams.Commands.StartExamAttempt;

public record StartExamAttemptCommand(int ExamId, int StudentId) : IRequest<StartExamAttemptResult>;

public record ExamQuestionForStudentDto(
    int QuestionId, string QuestionText, QuestionType QuestionType, decimal Marks,
    List<ChoiceForStudentDto>? Choices);

public record ChoiceForStudentDto(int Id, string ChoiceText); // من غير IsCorrect عشان الطالب ميشوفهاش

// RemainingSeconds بيعكس الوقت الفعلي المتبقي (بناءً على StartedAt الحقيقي)، مش مدة الامتحان
// الكاملة دايمًا - عشان لو الطالب عمل Resume (Refresh/إعادة فتح الصفحة) ميكسبش وقت إضافي مجانًا
public record StartExamAttemptResult(int AttemptId, int DurationMinutes, DateTime StartedAt, int RemainingSeconds, List<ExamQuestionForStudentDto> Questions);

public class StartExamAttemptCommandValidator : AbstractValidator<StartExamAttemptCommand>
{
    public StartExamAttemptCommandValidator()
    {
        RuleFor(x => x.ExamId).GreaterThan(0);
        RuleFor(x => x.StudentId).GreaterThan(0);
    }
}

public class StartExamAttemptCommandHandler : IRequestHandler<StartExamAttemptCommand, StartExamAttemptResult>
{
    private readonly IApplicationDbContext _db;

    public StartExamAttemptCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<StartExamAttemptResult> Handle(StartExamAttemptCommand request, CancellationToken cancellationToken)
    {
        var exam = await _db.Exams
            .Include(e => e.ExamQuestions).ThenInclude(eq => eq.Question).ThenInclude(q => q.Choices)
            .FirstOrDefaultAsync(e => e.Id == request.ExamId, cancellationToken)
            ?? throw new NotFoundException(nameof(Exam), request.ExamId);

        var now = DateTime.UtcNow;
        if (exam.StartDate.HasValue && now < exam.StartDate) throw new ConflictException("الامتحان لم يبدأ بعد.");
        if (exam.EndDate.HasValue && now > exam.EndDate) throw new ConflictException("انتهى الوقت المتاح لهذا الامتحان.");

        var hasActiveSubscription = await _db.Subscriptions.AnyAsync(s =>
            s.StudentId == request.StudentId &&
            s.CourseId == exam.CourseId &&
            s.Status == SubscriptionStatus.Active &&
            s.StartDate <= now && s.EndDate >= now, cancellationToken);
        if (!hasActiveSubscription)
            throw new ForbiddenAccessException();

        var existingAttempt = await _db.ExamAttempts
            .FirstOrDefaultAsync(a => a.ExamId == request.ExamId && a.StudentId == request.StudentId, cancellationToken);

        ExamAttempt attempt;

        if (existingAttempt is null)
        {
            attempt = new ExamAttempt
            {
                ExamId = request.ExamId,
                StudentId = request.StudentId,
                StartedAt = now,
                Status = ExamAttemptStatus.InProgress
            };
            _db.ExamAttempts.Add(attempt);
            await _db.SaveChangesAsync(cancellationToken);
        }
        else if (existingAttempt.Status == ExamAttemptStatus.InProgress)
        {
            var deadline = existingAttempt.StartedAt.AddMinutes(exam.DurationMinutes).AddMinutes(2);
            if (now <= deadline)
            {
                // 🔄 استئناف محاولة شغالة بالفعل (مثلًا الطالب عمل Refresh/فتح الصفحة تاني بالغلط) -
                // بنرجّعله نفس المحاولة بنفس StartedAt الأصلي (مش نبدأ مؤقت جديد من الصفر) عشان
                // يقدر يكمّل امتحانه بدل ما يتقفل عليه للأبد بسبب ConflictException قديمة
                attempt = existingAttempt;
            }
            else
            {
                // ⏰ المحاولة كانت لسه InProgress لكن وقتها خلص فعليًا (الطالب سايبها من غير تسليم -
                // كرش في المتصفح، قفل الجهاز، فصل نت طويل...). بنقفلها تلقائيًا دلوقتي (Status=Graded،
                // درجة الأسئلة اللي معملهاش أي إجابة = صفر) بدل ما تفضل عالقة InProgress للأبد من
                // غير نتيجة ومن غير أي إمكانية تانية - نفس مبدأ "امتحان له محاولة واحدة بس"
                existingAttempt.SubmittedAt = now;
                existingAttempt.Status = ExamAttemptStatus.Graded;
                existingAttempt.TotalScore = 0;
                await _db.SaveChangesAsync(cancellationToken);

                throw new ConflictException(
                    "انتهى الوقت المخصص لمحاولتك السابقة لهذا الامتحان من غير ما تسلّمها، فاتقفلت تلقائيًا. لا يمكن بدء محاولة جديدة.");
            }
        }
        else
        {
            throw new ConflictException("لقد قمت بمحاولة هذا الامتحان من قبل.");
        }

        var questions = exam.ExamQuestions.Select(eq => eq.Question).AsEnumerable();
        if (exam.ShuffleQuestions)
            questions = questions.OrderBy(_ => Guid.NewGuid());

        var dtoList = questions.Select(q => new ExamQuestionForStudentDto(
            q.Id, q.QuestionText, q.QuestionType,
            exam.ExamQuestions.First(eq => eq.QuestionId == q.Id).Marks,
            q.QuestionType switch
            {
                // MCQ/TrueFalse: بنعرض العناصر بنفس ترتيب إدخال المدرس (OrderIndex) عادي
                QuestionType.MCQ or QuestionType.TrueFalse =>
                    q.Choices.OrderBy(c => c.OrderIndex).Select(c => new ChoiceForStudentDto(c.Id, c.ChoiceText)).ToList(),
                // سؤال الترتيب: لازم نخلط العناصر عشوائيًا قبل ما نعرضها للطالب (Fisher-Yates بسيط
                // عن طريق GUID) عشان الترتيب الصحيح (OrderIndex) ميتكشفش من ترتيب العرض نفسه -
                // الطالب هو اللي المفروض يرتّبهم صح، مش يلاقيهم مرتبين له من الأول
                QuestionType.Order =>
                    q.Choices.OrderBy(_ => Guid.NewGuid()).Select(c => new ChoiceForStudentDto(c.Id, c.ChoiceText)).ToList(),
                _ => null
            }
        )).ToList();

        var elapsedSeconds = (int)(now - attempt.StartedAt).TotalSeconds;
        var remainingSeconds = Math.Max(0, exam.DurationMinutes * 60 - elapsedSeconds);

        return new StartExamAttemptResult(attempt.Id, exam.DurationMinutes, attempt.StartedAt, remainingSeconds, dtoList);
    }
}
