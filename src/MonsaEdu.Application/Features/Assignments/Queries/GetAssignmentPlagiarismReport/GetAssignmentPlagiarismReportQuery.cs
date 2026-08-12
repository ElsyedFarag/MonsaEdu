using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Common.Models;
using MonsaEdu.Application.Common.Utilities;

namespace MonsaEdu.Application.Features.Assignments.Queries.GetAssignmentPlagiarismReport;

// كشف التشابه/الغش بين الإجابات النصية لواجب معيّن - بنقارن كل زوج تسليمات ببعض
// (Pairwise) وبنرجّع بس الأزواج اللي تخطّت نسبة التشابه المحددة. ده تنبيه للمدرس مش حكم
// نهائي - ممكن يكون في تشابه شرعي (إجابة قياسية قصيرة، تعريف متفق عليه...)، فالقرار للمدرس
public record GetAssignmentPlagiarismReportQuery(int AssignmentId, int TeacherId, double? Threshold = null)
    : IRequest<AssignmentPlagiarismReportDto>;

public record AssignmentPlagiarismReportDto(
    int AssignmentId, int SubmissionsChecked, int SkippedTooShort, double ThresholdUsed,
    List<PlagiarismMatchDto> Matches);

public class GetAssignmentPlagiarismReportQueryHandler : IRequestHandler<GetAssignmentPlagiarismReportQuery, AssignmentPlagiarismReportDto>
{
    // النسبة الافتراضية لو المدرس مبعتش عتبة مخصصة - 50% تقاطع Shingles تقريبًا بيبقى
    // مؤشر معقول لبداية التحقيق من غير ما نغرق المدرس بتنبيهات كتير على تشابه سطحي عادي
    private const double DefaultThreshold = 0.5;
    private const int ExcerptLength = 160;

    private readonly IApplicationDbContext _db;

    public GetAssignmentPlagiarismReportQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<AssignmentPlagiarismReportDto> Handle(GetAssignmentPlagiarismReportQuery request, CancellationToken cancellationToken)
    {
        var ownsAssignment = await _db.Assignments
            .AnyAsync(a => a.Id == request.AssignmentId && a.TeacherId == request.TeacherId, cancellationToken);
        if (!ownsAssignment)
            throw new ForbiddenAccessException();

        var threshold = request.Threshold ?? DefaultThreshold;

        var submissions = await _db.AssignmentSubmissions
            .Include(s => s.Student).ThenInclude(st => st.User)
            .Where(s => s.AssignmentId == request.AssignmentId && s.AnswerText != null && s.AnswerText != "")
            .Select(s => new { s.Id, StudentName = s.Student.User.FullName, s.AnswerText })
            .ToListAsync(cancellationToken);

        // بنجهّز نص كل تسليم مرة واحدة بس (تطبيع + تقطيع) بدل ما نعيدها في كل مقارنة زوجية -
        // الفرق بين O(n) وO(n²) عمليات تطبيع لما عدد الطلاب يكبر
        var prepared = submissions
            .Select(s => new
            {
                s.Id,
                s.StudentName,
                s.AnswerText,
                Shingles = TextSimilarity.GetShingles(TextSimilarity.Normalize(s.AnswerText!)),
            })
            .ToList();

        var skippedTooShort = prepared.Count(p => p.Shingles.Count == 0);
        var comparable = prepared.Where(p => p.Shingles.Count > 0).ToList();

        var matches = new List<PlagiarismMatchDto>();
        for (var i = 0; i < comparable.Count; i++)
        {
            for (var j = i + 1; j < comparable.Count; j++)
            {
                var result = TextSimilarity.Compare(comparable[i].Shingles, comparable[j].Shingles);
                if (result.Score < threshold)
                    continue;

                matches.Add(new PlagiarismMatchDto(
                    comparable[i].Id, comparable[i].StudentName, Excerpt(comparable[i].AnswerText!),
                    comparable[j].Id, comparable[j].StudentName, Excerpt(comparable[j].AnswerText!),
                    Math.Round(result.Score * 100, 1), TextSimilarity.SeverityLabel(result.Score)));
            }
        }

        return new AssignmentPlagiarismReportDto(
            request.AssignmentId, submissions.Count, skippedTooShort, threshold,
            matches.OrderByDescending(m => m.SimilarityPercentage).ToList());
    }

    private static string Excerpt(string text) =>
        text.Length <= ExcerptLength ? text : string.Concat(text.AsSpan(0, ExcerptLength), "...");
}
