using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Common.Models;
using MonsaEdu.Application.Common.Utilities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Exams.Queries.GetExamPlagiarismReport;

// نفس فكرة كشف التشابه في الواجبات، لكن للأسئلة المقالية جوه الامتحان. الفرق المهم هنا:
// المقارنة لازم تبقى بين إجابات نفس السؤال بس (إجابتين لسؤالين مختلفين مقارنتهم ببعض
// معناها حاجة، فبنجمّع أول حاجة بالـ QuestionId وبنقارن جوه كل مجموعة لوحدها)
public record GetExamPlagiarismReportQuery(int ExamId, int TeacherId, int? QuestionId = null)
    : IRequest<ExamPlagiarismReportDto>;

public record ExamQuestionPlagiarismDto(
    int QuestionId, string QuestionExcerpt, int AnswersChecked, List<PlagiarismMatchDto> Matches);

public record ExamPlagiarismReportDto(int ExamId, double ThresholdUsed, List<ExamQuestionPlagiarismDto> Questions);

public class GetExamPlagiarismReportQueryHandler : IRequestHandler<GetExamPlagiarismReportQuery, ExamPlagiarismReportDto>
{
    private const double DefaultThreshold = 0.5;
    private const int ExcerptLength = 160;

    private readonly IApplicationDbContext _db;

    public GetExamPlagiarismReportQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<ExamPlagiarismReportDto> Handle(GetExamPlagiarismReportQuery request, CancellationToken cancellationToken)
    {
        var ownsExam = await _db.Exams.AnyAsync(e => e.Id == request.ExamId && e.TeacherId == request.TeacherId, cancellationToken);
        if (!ownsExam)
            throw new ForbiddenAccessException();

        // بس الأسئلة المقالية (Essay) - النص الحر هو اللي منطقي نكشف فيه نسخ؛ باقي الأنواع
        // (اختيار من متعدد، صح/خطأ...) إجاباتها منظّمة (ID اختيار) مش نص حر أصلًا
        var answersQuery = _db.ExamAnswers
            .Include(a => a.ExamAttempt).ThenInclude(at => at.Student).ThenInclude(s => s.User)
            .Include(a => a.Question)
            .Where(a => a.ExamAttempt.ExamId == request.ExamId
                && a.Question.QuestionType == QuestionType.Essay
                && a.AnswerText != null && a.AnswerText != "");

        if (request.QuestionId.HasValue)
            answersQuery = answersQuery.Where(a => a.QuestionId == request.QuestionId);

        var answers = await answersQuery
            .Select(a => new
            {
                a.QuestionId,
                QuestionText = a.Question.QuestionText,
                StudentName = a.ExamAttempt.Student.User.FullName,
                a.Id,
                a.AnswerText,
            })
            .ToListAsync(cancellationToken);

        var threshold = DefaultThreshold;

        var questionGroups = answers
            .GroupBy(a => new { a.QuestionId, a.QuestionText })
            .Select(group =>
            {
                // نفس المنطق: تجهيز (تطبيع + تقطيع) مرة واحدة لكل إجابة قبل المقارنات الزوجية
                var prepared = group
                    .Select(a => new
                    {
                        a.Id,
                        a.StudentName,
                        a.AnswerText,
                        Shingles = TextSimilarity.GetShingles(TextSimilarity.Normalize(a.AnswerText!)),
                    })
                    .Where(a => a.Shingles.Count > 0)
                    .ToList();

                var matches = new List<PlagiarismMatchDto>();
                for (var i = 0; i < prepared.Count; i++)
                {
                    for (var j = i + 1; j < prepared.Count; j++)
                    {
                        var result = TextSimilarity.Compare(prepared[i].Shingles, prepared[j].Shingles);
                        if (result.Score < threshold)
                            continue;

                        matches.Add(new(
                            prepared[i].Id, prepared[i].StudentName, Excerpt(prepared[i].AnswerText!),
                            prepared[j].Id, prepared[j].StudentName, Excerpt(prepared[j].AnswerText!),
                            Math.Round(result.Score * 100, 1), TextSimilarity.SeverityLabel(result.Score)));
                    }
                }

                return new ExamQuestionPlagiarismDto(
                    group.Key.QuestionId, Excerpt(group.Key.QuestionText), group.Count(),
                    matches.OrderByDescending(m => m.SimilarityPercentage).ToList());
            })
            // نعرض بس الأسئلة اللي طلع فيها تشابه فعلي - سؤال من غير أي تنبيه مش محتاج
            // ياخد مكان في التقرير
            .Where(q => q.Matches.Count > 0)
            .ToList();

        return new ExamPlagiarismReportDto(request.ExamId, threshold, questionGroups);
    }

    private static string Excerpt(string text) =>
        text.Length <= ExcerptLength ? text : string.Concat(text.AsSpan(0, ExcerptLength), "...");
}
