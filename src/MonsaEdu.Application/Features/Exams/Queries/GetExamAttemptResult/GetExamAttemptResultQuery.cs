using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Exams.Queries.GetExamAttemptResult;

public record AnswerResultDto(int AnswerId, int QuestionId, string QuestionText, string? AnswerText, string? UploadedFileUrl, decimal? ObtainedMarks, decimal Marks, bool? IsCorrect, string? TeacherFeedback);

public record ExamAttemptResultDto(int AttemptId, string ExamTitle, decimal? TotalScore, decimal MaxScore, string Status, int TabSwitchCount, List<AnswerResultDto> Answers);

// لو الطلب جاي من طالب أو مدرس، لازم يكون هو صاحب المحاولة أو مدرس الامتحان.
// IsPrivilegedStaff لازم تتحدد صراحةً من الكنترولر (Admin/SuperAdmin بس) - مش بمجرد إن
// الطالب/المدرس IDs جاية null، عشان أي دور تالت (زي Parent) ميقدرش يتجاوز الفحص عن طريق
// إنه مش Student ومش Teacher (كان ده سبب ثغرة IDOR سابقة هنا - راجع تعليق الإصلاح في الكنترولر).
public record GetExamAttemptResultQuery(
    int AttemptId, int? RequesterStudentId = null, int? RequesterTeacherId = null, bool IsPrivilegedStaff = false) : IRequest<ExamAttemptResultDto>;

public class GetExamAttemptResultQueryHandler : IRequestHandler<GetExamAttemptResultQuery, ExamAttemptResultDto>
{
    private readonly IApplicationDbContext _db;

    public GetExamAttemptResultQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<ExamAttemptResultDto> Handle(GetExamAttemptResultQuery request, CancellationToken cancellationToken)
    {
        var attempt = await _db.ExamAttempts
            .Include(a => a.Exam).ThenInclude(e => e.ExamQuestions)
            .Include(a => a.Answers).ThenInclude(an => an.Question).ThenInclude(q => q.Choices)
            .FirstOrDefaultAsync(a => a.Id == request.AttemptId, cancellationToken)
            ?? throw new NotFoundException(nameof(ExamAttempt), request.AttemptId);

        if (request.RequesterStudentId.HasValue && attempt.StudentId != request.RequesterStudentId)
            throw new ForbiddenAccessException();
        if (request.RequesterTeacherId.HasValue && attempt.Exam.TeacherId != request.RequesterTeacherId)
            throw new ForbiddenAccessException();

        // لو الطلب مش من صاحب المحاولة (طالب) ولا من مدرس الامتحان، لازم يكون موظف مخوّل صراحةً
        // (Admin/SuperAdmin) - أي حالة تانية (زي حساب Parent، أو أي دور مستقبلي) تتمنع بشكل افتراضي.
        if (!request.RequesterStudentId.HasValue && !request.RequesterTeacherId.HasValue && !request.IsPrivilegedStaff)
            throw new ForbiddenAccessException();

        var maxScore = attempt.Exam.ExamQuestions.Sum(eq => eq.Marks);

        var answers = attempt.Answers.Select(a => new AnswerResultDto(
            a.Id,
            a.QuestionId,
            a.Question.QuestionText,
            // سؤال الترتيب: AnswerText مخزّن كـ JSON لمعرّفات الـ Choices اللي رتّبها الطالب (راجع
            // SubmitExamAttemptCommandHandler) - هنا بنحوّلها لنص مقروء (العناصر مفصولة بـ ←) بدل
            // ما نعرض أرقام المعرّفات الخام للطالب/المدرس وقت مراجعة النتيجة
            a.Question.QuestionType == QuestionType.Order
                ? FormatOrderAnswer(a.AnswerText, a.Question.Choices)
                : a.AnswerText,
            a.UploadedFileUrl,
            a.ObtainedMarks,
            attempt.Exam.ExamQuestions.First(eq => eq.QuestionId == a.QuestionId).Marks,
            a.IsCorrect,
            a.TeacherFeedback
        )).ToList();

        return new ExamAttemptResultDto(
            attempt.Id, attempt.Exam.Title, attempt.TotalScore, maxScore, attempt.Status.ToString(), attempt.TabSwitchCount, answers);
    }

    private static string? FormatOrderAnswer(string? answerTextJson, ICollection<QuestionChoice> choices)
    {
        if (string.IsNullOrWhiteSpace(answerTextJson)) return null;
        try
        {
            var orderedIds = System.Text.Json.JsonSerializer.Deserialize<List<int>>(answerTextJson);
            if (orderedIds is null || orderedIds.Count == 0) return null;
            var textById = choices.ToDictionary(c => c.Id, c => c.ChoiceText);
            return string.Join(" ← ", orderedIds.Select(id => textById.GetValueOrDefault(id, "؟")));
        }
        catch (System.Text.Json.JsonException)
        {
            // إجابة قديمة/تالفة (مثلًا محاولة اتسجلت قبل تفعيل التصحيح التلقائي للترتيب) - بنرجّع
            // النص الخام بدل ما نفشل الطلب بالكامل
            return answerTextJson;
        }
    }
}
