using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Analytics.Queries.GetStudentLearningAnalytics;

// نقطة واحدة على رسم بياني "التقدم عبر الوقت": نتيجة امتحان أو واجب متصحّح، محوّلة لنسبة مئوية
// موحّدة (بغض النظر عن الدرجة العظمى الأصلية) عشان تتقارن مع بعضها على نفس المحور الرأسي
public record ProgressPointDto(DateTime Date, string Title, string Type, int SubjectId, string SubjectName, decimal PercentScore);

// متوسط أداء الطالب في مادة معينة عبر كل امتحاناته وواجباته فيها - القائمة مرتبة تصاعديًا
// (الأضعف أولًا) عشان الواجهة تقدر تبرز "نقاط الضعف حسب الموضوع" بسهولة من غير أي منطق إضافي
public record WeakSubjectDto(int SubjectId, string SubjectName, decimal AveragePercent, int ItemsCount);

// TrendPercent: الفرق بين متوسط نص الرصد الأحدث زمنيًا ومتوسط نص الأقدم (موجب = تحسّن،
// سالب = تراجع) - null لو مفيش بيانات كافية (أقل من رصدين) نحسب عليها اتجاه معنوي
public record LearningAnalyticsSummaryDto(decimal? OverallAveragePercent, int TotalGradedItems, decimal? TrendPercent);

public record LearningAnalyticsDto(LearningAnalyticsSummaryDto Summary, List<ProgressPointDto> ProgressOverTime, List<WeakSubjectDto> WeakSubjects);

// تحليلات التعلّم (Learning Analytics) للطالب نفسه - مش مجرد الدرجة النهائية لكل امتحان لوحده،
// ده تجميع عبر الوقت وعبر المواد عشان يوضّح اتجاه التقدم ونقاط الضعف الحقيقية
public record GetStudentLearningAnalyticsQuery(int StudentId) : IRequest<LearningAnalyticsDto>;

public class GetStudentLearningAnalyticsQueryHandler : IRequestHandler<GetStudentLearningAnalyticsQuery, LearningAnalyticsDto>
{
    private readonly IApplicationDbContext _db;

    public GetStudentLearningAnalyticsQueryHandler(IApplicationDbContext db) => _db = db;

    public Task<LearningAnalyticsDto> Handle(GetStudentLearningAnalyticsQuery request, CancellationToken cancellationToken)
        => AnalyticsQueries.BuildForStudentAsync(_db, request.StudentId, courseId: null, cancellationToken);
}

// نفس التحليلات لطالب مرتبط بولي أمر - بيتأكد إن رابط الأبوة "موافَق عليه" من الإدارة الأول
// (نفس فكرة GetChildAttendanceQuery)
public record GetChildLearningAnalyticsQuery(int ParentId, int StudentId) : IRequest<LearningAnalyticsDto>;

public class GetChildLearningAnalyticsQueryHandler : IRequestHandler<GetChildLearningAnalyticsQuery, LearningAnalyticsDto>
{
    private readonly IApplicationDbContext _db;

    public GetChildLearningAnalyticsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<LearningAnalyticsDto> Handle(GetChildLearningAnalyticsQuery request, CancellationToken cancellationToken)
    {
        var linkApproved = await _db.ParentStudentLinks.AnyAsync(l =>
            l.ParentId == request.ParentId && l.StudentId == request.StudentId && l.Status == LinkStatus.Approved, cancellationToken);
        if (!linkApproved)
            throw new ForbiddenAccessException();

        return await AnalyticsQueries.BuildForStudentAsync(_db, request.StudentId, courseId: null, cancellationToken);
    }
}

// منطق مشترك لبناء تحليلات التعلّم لأي طالب - مستخدم من الطالب نفسه، ولي الأمر، وكمان المدرس
// (لطالب بعينه داخل مادته - راجع GetCourseStudentAnalyticsQuery في GetCourseAnalyticsQuery.cs)
internal static class AnalyticsQueries
{
    public static async Task<LearningAnalyticsDto> BuildForStudentAsync(
        IApplicationDbContext db, int studentId, int? courseId, CancellationToken cancellationToken)
    {
        var examQuery = db.ExamAttempts
            // لازم Status == Graded بالظبط - راجع نفس الملاحظة في GetCourseAnalyticsQuery
            .Where(a => a.StudentId == studentId && a.TotalScore != null && a.Status == ExamAttemptStatus.Graded);
        if (courseId.HasValue)
            examQuery = examQuery.Where(a => a.Exam.CourseId == courseId.Value);

        var examRows = await examQuery
            .Select(a => new
            {
                Date = a.SubmittedAt ?? a.StartedAt,
                Title = a.Exam.Title,
                Score = a.TotalScore!.Value,
                MaxMarks = a.Exam.TotalMarks ?? a.Exam.ExamQuestions.Sum(q => q.Marks),
                SubjectId = a.Exam.Course.SubjectId,
                SubjectName = a.Exam.Course.Subject.Name,
            })
            .ToListAsync(cancellationToken);

        var assignmentQuery = db.AssignmentSubmissions
            .Where(s => s.StudentId == studentId && s.Marks != null && s.Assignment.MaxMarks != null && s.Assignment.MaxMarks > 0);
        if (courseId.HasValue)
            assignmentQuery = assignmentQuery.Where(s => s.Assignment.CourseId == courseId.Value);

        var assignmentRows = await assignmentQuery
            .Select(s => new
            {
                Date = s.SubmittedAt,
                Title = s.Assignment.Title,
                Score = s.Marks!.Value,
                MaxMarks = s.Assignment.MaxMarks!.Value,
                SubjectId = s.Assignment.Course.SubjectId,
                SubjectName = s.Assignment.Course.Subject.Name,
            })
            .ToListAsync(cancellationToken);

        var points = new List<ProgressPointDto>();
        points.AddRange(examRows.Where(r => r.MaxMarks > 0)
            .Select(r => new ProgressPointDto(r.Date, r.Title, "Exam", r.SubjectId, r.SubjectName, Math.Round(r.Score / r.MaxMarks * 100, 1))));
        points.AddRange(assignmentRows
            .Select(r => new ProgressPointDto(r.Date, r.Title, "Assignment", r.SubjectId, r.SubjectName, Math.Round(r.Score / r.MaxMarks * 100, 1))));

        points = points.OrderBy(p => p.Date).ToList();

        var weakSubjects = points
            .GroupBy(p => new { p.SubjectId, p.SubjectName })
            .Select(g => new WeakSubjectDto(g.Key.SubjectId, g.Key.SubjectName, Math.Round(g.Average(p => p.PercentScore), 1), g.Count()))
            .OrderBy(w => w.AveragePercent)
            .ToList();

        decimal? overallAverage = points.Count > 0 ? Math.Round(points.Average(p => p.PercentScore), 1) : null;

        decimal? trend = null;
        if (points.Count >= 2)
        {
            var half = points.Count / 2;
            var olderAvg = points.Take(half).Average(p => p.PercentScore);
            var recentAvg = points.Skip(half).Average(p => p.PercentScore);
            trend = Math.Round(recentAvg - olderAvg, 1);
        }

        var summary = new LearningAnalyticsSummaryDto(overallAverage, points.Count, trend);
        return new LearningAnalyticsDto(summary, points, weakSubjects);
    }
}
