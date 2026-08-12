using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Analytics.Queries.GetStudentLearningAnalytics;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Analytics.Queries.GetCourseAnalytics;

// نقطة واحدة على رسم اتجاه أداء الفصل ككل: متوسط درجات كل الطلاب في امتحان بعينه (يمثّل
// موضوع/فصل داخل المادة)، مرتبة زمنيًا حسب تاريخ الامتحان
public record ClassProgressPointDto(int ExamId, string ExamTitle, DateTime Date, decimal AveragePercent, int AttemptsCount);

// نفس فكرة الامتحان كـ"موضوع" لكن مرتبة تصاعديًا حسب المتوسط - الأضعف (وبالتالي الأكثر
// احتياجًا لمراجعة من المدرس) يظهر أول القائمة
public record WeakTopicDto(int ExamId, string ExamTitle, decimal AveragePercent, int AttemptsCount);

// أداء كل طالب في المادة - مرتبة تصاعديًا حسب المتوسط عشان المدرس يشوف الطلاب المتعثرين بسرعة
public record StudentPerformanceDto(int StudentId, string StudentName, decimal AveragePercent, int ItemsCount);

public record CourseAnalyticsDto(
    List<ClassProgressPointDto> ClassProgressOverTime,
    List<WeakTopicDto> WeakestTopics,
    List<StudentPerformanceDto> StudentBreakdown);

// تحليلات تعلّم على مستوى المادة (للمدرس، صاحب المادة بس) - تقدم الفصل ككل عبر الوقت،
// وأضعف المواضيع (الامتحانات)، وترتيب الطلاب حسب الأداء
public record GetCourseAnalyticsQuery(int CourseId, int TeacherId) : IRequest<CourseAnalyticsDto>;

public class GetCourseAnalyticsQueryHandler : IRequestHandler<GetCourseAnalyticsQuery, CourseAnalyticsDto>
{
    private readonly IApplicationDbContext _db;

    public GetCourseAnalyticsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CourseAnalyticsDto> Handle(GetCourseAnalyticsQuery request, CancellationToken cancellationToken)
    {
        var ownsCourse = await _db.Courses.AnyAsync(c => c.Id == request.CourseId && c.TeacherId == request.TeacherId, cancellationToken);
        if (!ownsCourse)
            throw new ForbiddenAccessException();

        var attemptRows = await _db.ExamAttempts
            // لازم Status == Graded بالظبط، مش بس != InProgress: محاولة بحالة Submitted لسه
            // منتظرة تصحيح يدوي (أسئلة مقالية)، ودرجتها المؤقتة بتحسب بس الأسئلة المصحّحة
            // أوتوماتيك مقابل الدرجة الكلية للامتحان كاملة - يعني نسبة أقل من الحقيقة لو اتحسبت.
            .Where(a => a.Exam.CourseId == request.CourseId && a.TotalScore != null && a.Status == ExamAttemptStatus.Graded)
            .Select(a => new
            {
                a.Exam.Id,
                a.Exam.Title,
                Date = a.Exam.StartDate ?? a.StartedAt,
                a.StudentId,
                StudentName = a.Student.User.FullName,
                Score = a.TotalScore!.Value,
                MaxMarks = a.Exam.TotalMarks ?? a.Exam.ExamQuestions.Sum(q => q.Marks),
            })
            .ToListAsync(cancellationToken);

        var scored = attemptRows
            .Where(r => r.MaxMarks > 0)
            .Select(r => new { r.Id, r.Title, r.Date, r.StudentId, r.StudentName, Percent = Math.Round(r.Score / r.MaxMarks * 100, 1) })
            .ToList();

        var classProgress = scored
            .GroupBy(r => new { r.Id, r.Title, r.Date })
            .Select(g => new ClassProgressPointDto(g.Key.Id, g.Key.Title, g.Key.Date, Math.Round(g.Average(r => r.Percent), 1), g.Count()))
            .OrderBy(p => p.Date)
            .ToList();

        var weakestTopics = classProgress
            .Select(p => new WeakTopicDto(p.ExamId, p.ExamTitle, p.AveragePercent, p.AttemptsCount))
            .OrderBy(t => t.AveragePercent)
            .ToList();

        var studentBreakdown = scored
            .GroupBy(r => new { r.StudentId, r.StudentName })
            .Select(g => new StudentPerformanceDto(g.Key.StudentId, g.Key.StudentName, Math.Round(g.Average(r => r.Percent), 1), g.Count()))
            .OrderBy(s => s.AveragePercent)
            .ToList();

        return new CourseAnalyticsDto(classProgress, weakestTopics, studentBreakdown);
    }
}

// تحليلات طالب واحد بعينه من منظور المدرس - نفس شكل تحليلات الطالب لنفسه، لكن محصورة
// بالمادة اللي المدرس يملكها فقط (حتى لو الطالب مشترك في مواد تانية لمدرسين غيره)
public record GetCourseStudentAnalyticsQuery(int CourseId, int TeacherId, int StudentId) : IRequest<LearningAnalyticsDto>;

public class GetCourseStudentAnalyticsQueryHandler : IRequestHandler<GetCourseStudentAnalyticsQuery, LearningAnalyticsDto>
{
    private readonly IApplicationDbContext _db;

    public GetCourseStudentAnalyticsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<LearningAnalyticsDto> Handle(GetCourseStudentAnalyticsQuery request, CancellationToken cancellationToken)
    {
        var ownsCourse = await _db.Courses.AnyAsync(c => c.Id == request.CourseId && c.TeacherId == request.TeacherId, cancellationToken);
        if (!ownsCourse)
            throw new ForbiddenAccessException();

        return await AnalyticsQueries.BuildForStudentAsync(_db, request.StudentId, request.CourseId, cancellationToken);
    }
}
