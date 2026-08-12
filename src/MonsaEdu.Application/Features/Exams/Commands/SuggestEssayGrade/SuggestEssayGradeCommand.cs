using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Exams.Commands.SuggestEssayGrade;

// اقتراح تصحيح أولي بالذكاء الاصطناعي لإجابة سؤال مقالي في امتحان - النتيجة هنا اقتراح بس،
// مبتتخزّنش في قاعدة البيانات ومفيش أي تأثير على درجة الطالب. المدرس بيشوف الاقتراح، يعدّله
// لو حاب، وبعدين يأكّد الدرجة الفعلية عن طريق GradeEssayAnswerCommand العادي (نفس المسار
// اللي كان موجود قبل الميزة دي بالظبط) - فالذكاء الاصطناعي مرحلة مساعدة قبل القرار البشري، مش بديل عنه
public record SuggestEssayGradeCommand(int ExamAnswerId, int TeacherId, string? ModelAnswerOrRubric)
    : IRequest<SuggestEssayGradeResult>;

// IsAvailable=false يعني الخدمة معطّلة أو فشل الاستدعاء (شبكة، Timeout...) - الفرونت إند
// في الحالة دي المفروض يخفي قسم اقتراح الذكاء الاصطناعي ويسيب المدرس يصحّح يدويًا عادي
// من غير ما يعتبرها خطأ يوقف الشاشة
public record SuggestEssayGradeResult(
    bool IsAvailable, decimal? SuggestedMarks, decimal MaxMarks,
    string? FeedbackAr, string? RationaleAr, string? Confidence);

public class SuggestEssayGradeCommandHandler : IRequestHandler<SuggestEssayGradeCommand, SuggestEssayGradeResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IEssayGradingAiClient _aiClient;

    public SuggestEssayGradeCommandHandler(IApplicationDbContext db, IEssayGradingAiClient aiClient)
    {
        _db = db;
        _aiClient = aiClient;
    }

    public async Task<SuggestEssayGradeResult> Handle(SuggestEssayGradeCommand request, CancellationToken cancellationToken)
    {
        var answer = await _db.ExamAnswers
            .Include(a => a.ExamAttempt).ThenInclude(at => at.Exam).ThenInclude(e => e.ExamQuestions)
            .Include(a => a.Question).ThenInclude(q => q.Choices)
            .FirstOrDefaultAsync(a => a.Id == request.ExamAnswerId, cancellationToken)
            ?? throw new NotFoundException("ExamAnswer", request.ExamAnswerId);

        if (answer.ExamAttempt.Exam.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        if (answer.Question.QuestionType != QuestionType.Essay)
            throw new ConflictException("التقييم بالذكاء الاصطناعي متاح للأسئلة المقالية بس.");

        if (string.IsNullOrWhiteSpace(answer.AnswerText))
            throw new ConflictException("الطالب لسه ماكتبش إجابة نصية لهذا السؤال.");

        // درجة السؤال جوه الامتحان ده تحديدًا (ممكن تختلف عن Marks الافتراضية في بنك الأسئلة
        // لو المدرس غيّرها وقت بناء الامتحان) - بنجيبها من ExamQuestion نفسه
        var examQuestion = answer.ExamAttempt.Exam.ExamQuestions.First(eq => eq.QuestionId == answer.QuestionId).Marks;

        if (!_aiClient.IsEnabled)
            return new SuggestEssayGradeResult(false, null, examQuestion, null, null, null);

        var suggestion = await _aiClient.SuggestGradeAsync(
            new EssayGradingRequest(answer.Question.QuestionText, answer.AnswerText, examQuestion, request.ModelAnswerOrRubric),
            cancellationToken);

        if (suggestion is null)
            return new SuggestEssayGradeResult(false, null, examQuestion, null, null, null);

        return new SuggestEssayGradeResult(
            true, suggestion.SuggestedMarks, examQuestion, suggestion.FeedbackAr, suggestion.RationaleAr, suggestion.Confidence.ToString());
    }
}
