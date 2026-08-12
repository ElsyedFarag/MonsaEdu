using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;
using MonsaEdu.Infrastructure.Persistence;

namespace MonsaEdu.Application.Tests.Exams;

// بيجهّز أبسط بيانات ممكنة (امتحان + أسئلة + محاولة + اشتراك فعّال) كافية لتشغيل
// SubmitExamAttemptCommandHandler من غير ما نضطر ننشئ Course/Teacher/Student كاملين -
// مش محتاجين لهم فعليًا لأن الـ Handler بيتعامل مع الـ Id بتوعهم كأرقام بس (راجع ملحوظة
// عن سلوك InMemory provider مع الـ Foreign Keys في TestDbContextFactory)
public static class ExamTestDataBuilder
{
    public const int StudentId = 1;
    public const int CourseId = 10;
    public const int TeacherId = 20;
    public const int SubjectId = 30;

    public static async Task<(Exam Exam, ExamAttempt Attempt, QuestionBank McqQuestion, QuestionBank EssayQuestion)>
        SeedExamWithMcqAndEssayAsync(ApplicationDbContext db, DateTime? startedAt = null, int durationMinutes = 60)
    {
        var mcqQuestion = new QuestionBank
        {
            TeacherId = TeacherId,
            SubjectId = SubjectId,
            QuestionText = "ناتج 2 + 2 = ؟",
            QuestionType = QuestionType.MCQ,
            Marks = 5,
            Choices = new List<QuestionChoice>
            {
                new() { ChoiceText = "3", IsCorrect = false, OrderIndex = 0 },
                new() { ChoiceText = "4", IsCorrect = true, OrderIndex = 1 },
            }
        };

        var essayQuestion = new QuestionBank
        {
            TeacherId = TeacherId,
            SubjectId = SubjectId,
            QuestionText = "اشرح نظرية فيثاغورس",
            QuestionType = QuestionType.Essay,
            Marks = 10,
        };

        db.QuestionBank.AddRange(mcqQuestion, essayQuestion);
        await db.SaveChangesAsync();

        var exam = new Exam
        {
            CourseId = CourseId,
            TeacherId = TeacherId,
            Title = "امتحان تجريبي",
            DurationMinutes = durationMinutes,
            TotalMarks = 15,
            PassingPercentage = 50,
            ExamQuestions = new List<ExamQuestion>
            {
                new() { QuestionId = mcqQuestion.Id, Marks = 5, OrderIndex = 0 },
                new() { QuestionId = essayQuestion.Id, Marks = 10, OrderIndex = 1 },
            }
        };
        db.Exams.Add(exam);

        db.Subscriptions.Add(new Subscription
        {
            StudentId = StudentId,
            CourseId = CourseId,
            PlanId = 1,
            StartDate = DateTime.UtcNow.AddDays(-10),
            EndDate = DateTime.UtcNow.AddDays(10),
            Status = SubscriptionStatus.Active,
        });

        await db.SaveChangesAsync();

        var attempt = new ExamAttempt
        {
            ExamId = exam.Id,
            StudentId = StudentId,
            StartedAt = startedAt ?? DateTime.UtcNow,
            Status = ExamAttemptStatus.InProgress,
        };
        db.ExamAttempts.Add(attempt);
        await db.SaveChangesAsync();

        return (exam, attempt, mcqQuestion, essayQuestion);
    }

    // امتحان بسؤال ترتيب واحد بس (4 عناصر) - مستخدم في اختبارات التصحيح التلقائي لسؤال الترتيب
    // (راجع SubmitExamAttemptCommandHandler، حالة QuestionType.Order). الترتيب الصحيح هنا هو
    // ترتيب الإدخال (OrderIndex 0..3): "الأول"، "الثاني"، "الثالث"، "الرابع"
    public static async Task<(Exam Exam, ExamAttempt Attempt, QuestionBank OrderQuestion)>
        SeedExamWithOrderQuestionAsync(ApplicationDbContext db)
    {
        var orderQuestion = new QuestionBank
        {
            TeacherId = TeacherId,
            SubjectId = SubjectId,
            QuestionText = "رتّب الخطوات",
            QuestionType = QuestionType.Order,
            Marks = 8,
            Choices = new List<QuestionChoice>
            {
                new() { ChoiceText = "الأول", OrderIndex = 0 },
                new() { ChoiceText = "الثاني", OrderIndex = 1 },
                new() { ChoiceText = "الثالث", OrderIndex = 2 },
                new() { ChoiceText = "الرابع", OrderIndex = 3 },
            }
        };

        db.QuestionBank.Add(orderQuestion);
        await db.SaveChangesAsync();

        var exam = new Exam
        {
            CourseId = CourseId,
            TeacherId = TeacherId,
            Title = "امتحان ترتيب تجريبي",
            DurationMinutes = 60,
            TotalMarks = 8,
            PassingPercentage = 50,
            ExamQuestions = new List<ExamQuestion>
            {
                new() { QuestionId = orderQuestion.Id, Marks = 8, OrderIndex = 0 },
            }
        };
        db.Exams.Add(exam);

        db.Subscriptions.Add(new Subscription
        {
            StudentId = StudentId,
            CourseId = CourseId,
            PlanId = 1,
            StartDate = DateTime.UtcNow.AddDays(-10),
            EndDate = DateTime.UtcNow.AddDays(10),
            Status = SubscriptionStatus.Active,
        });

        await db.SaveChangesAsync();

        var attempt = new ExamAttempt
        {
            ExamId = exam.Id,
            StudentId = StudentId,
            StartedAt = DateTime.UtcNow,
            Status = ExamAttemptStatus.InProgress,
        };
        db.ExamAttempts.Add(attempt);
        await db.SaveChangesAsync();

        return (exam, attempt, orderQuestion);
    }
}
