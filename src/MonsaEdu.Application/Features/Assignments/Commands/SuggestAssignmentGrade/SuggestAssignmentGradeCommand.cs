using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Assignments.Commands.SuggestAssignmentGrade;

// نفس فكرة SuggestEssayGradeCommand بالظبط لكن لتسليمات الواجبات - اقتراح بس، مبيتخزّنش،
// ومفيش تأثير على درجة الطالب لحد ما المدرس يأكّدها فعليًا عن طريق GradeAssignmentCommand
public record SuggestAssignmentGradeCommand(int SubmissionId, int TeacherId, string? ModelAnswerOrRubric)
    : IRequest<SuggestAssignmentGradeResult>;

public record SuggestAssignmentGradeResult(
    bool IsAvailable, decimal? SuggestedMarks, decimal? MaxMarks,
    string? FeedbackAr, string? RationaleAr, string? Confidence);

public class SuggestAssignmentGradeCommandHandler : IRequestHandler<SuggestAssignmentGradeCommand, SuggestAssignmentGradeResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IEssayGradingAiClient _aiClient;

    public SuggestAssignmentGradeCommandHandler(IApplicationDbContext db, IEssayGradingAiClient aiClient)
    {
        _db = db;
        _aiClient = aiClient;
    }

    public async Task<SuggestAssignmentGradeResult> Handle(SuggestAssignmentGradeCommand request, CancellationToken cancellationToken)
    {
        var submission = await _db.AssignmentSubmissions
            .Include(s => s.Assignment)
            .FirstOrDefaultAsync(s => s.Id == request.SubmissionId, cancellationToken)
            ?? throw new NotFoundException("AssignmentSubmission", request.SubmissionId);

        if (submission.Assignment.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        if (string.IsNullOrWhiteSpace(submission.AnswerText))
            throw new ConflictException("التسليم ده ملف مرفوع من غير إجابة نصية - التقييم بالذكاء الاصطناعي محتاج نص يقرأه.");

        // الدرجة النهائية للواجب اختيارية أصلًا (MaxMarks nullable) - لو المدرس ماحددهاش،
        // بنسيب الذكاء الاصطناعي يقيّم على مقياس افتراضي من 10 (بس نوضح ده في الطلب نفسه)
        var maxMarks = submission.Assignment.MaxMarks ?? 10;

        if (!_aiClient.IsEnabled)
            return new SuggestAssignmentGradeResult(false, null, submission.Assignment.MaxMarks, null, null, null);

        var rubric = BuildRubric(request.ModelAnswerOrRubric, submission.Assignment.Description);

        var suggestion = await _aiClient.SuggestGradeAsync(
            new EssayGradingRequest(submission.Assignment.Title, submission.AnswerText, maxMarks, rubric),
            cancellationToken);

        if (suggestion is null)
            return new SuggestAssignmentGradeResult(false, null, submission.Assignment.MaxMarks, null, null, null);

        return new SuggestAssignmentGradeResult(
            true, suggestion.SuggestedMarks, submission.Assignment.MaxMarks,
            suggestion.FeedbackAr, suggestion.RationaleAr, suggestion.Confidence.ToString());
    }

    // بندمج وصف الواجب الأصلي (لو موجود) مع أي معيار تصحيح كتبه المدرس وقت الطلب - كل سياق
    // إضافي بيحسّن دقة التقييم، وده أرخص بكتير من إضافة حقل جديد في قاعدة البيانات
    private static string? BuildRubric(string? teacherProvidedRubric, string? assignmentDescription)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(assignmentDescription))
            parts.Add($"وصف الواجب الأصلي: {assignmentDescription}");
        if (!string.IsNullOrWhiteSpace(teacherProvidedRubric))
            parts.Add($"معايير التصحيح من المدرس: {teacherProvidedRubric}");

        return parts.Count == 0 ? null : string.Join("\n", parts);
    }
}
