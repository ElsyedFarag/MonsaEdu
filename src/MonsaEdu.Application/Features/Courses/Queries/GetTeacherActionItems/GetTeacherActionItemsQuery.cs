using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Courses.Queries.GetTeacherActionItems;

// عناصر تحتاج فعل فوري من المدرس - على عكس أداء المواد (تحليلي/للاطلاع)، دي أشياء بتنتظر
// المدرس تحديدًا عشان الطالب ياخد نتيجته أو رد. بترجّع أعلى 5 عناصر لكل نوع (مرتبة بعدد الأكبر
// أولًا) بالإضافة للإجمالي الكامل، عشان كارت الداشبورد يقدر يعرض ملخص وروابط مباشرة للتصحيح
public record GetTeacherActionItemsQuery(int TeacherId) : IRequest<TeacherActionItemsDto>;

public record PendingExamGradingDto(int ExamId, string ExamTitle, string CourseTitle, int PendingAttemptsCount);

public record PendingAssignmentGradingDto(int AssignmentId, string AssignmentTitle, string CourseTitle, int PendingSubmissionsCount);

public record UnansweredQuestionsDto(int CourseId, string CourseTitle, int UnansweredCount);

public record TeacherActionItemsDto(
    int TotalPendingExamAttempts,
    int TotalPendingAssignmentSubmissions,
    int TotalUnansweredQuestions,
    List<PendingExamGradingDto> ExamsNeedingGrading,
    List<PendingAssignmentGradingDto> AssignmentsNeedingGrading,
    List<UnansweredQuestionsDto> CoursesWithUnansweredQuestions);

public class GetTeacherActionItemsQueryHandler : IRequestHandler<GetTeacherActionItemsQuery, TeacherActionItemsDto>
{
    private readonly IApplicationDbContext _db;

    public GetTeacherActionItemsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<TeacherActionItemsDto> Handle(GetTeacherActionItemsQuery request, CancellationToken cancellationToken)
    {
        // ملحوظة: OrderByDescending هنا متعمول بعد ToListAsync (في الذاكرة) مش جوه الاستعلام
        // نفسه - لما بيتحط قبل التنفيذ، EF Core بيفشل في ترجمة GroupBy+Select (فيه g.Count())
        // متبوعة بترتيب على القيمة الناتجة، خصوصًا مع الـ joins الضمنية الناتجة عن الوصول
        // لخصائص Navigation زي Exam.Course.TeacherId. الترتيب على قايمة صغيرة (أعلى 5 بس
        // مطلوبين) في الذاكرة بعد كده أرخص وأضمن من محاولة نخلي EF يترجمه لـ SQL

        // محاولات امتحان اتسلّمت ولسه محتاجة تصحيح (أسئلة مقالية غالبًا) - مجمّعة حسب الامتحان
        var examsNeedingGrading = (await _db.ExamAttempts
            .Where(a => a.Status == ExamAttemptStatus.Submitted && a.Exam.Course.TeacherId == request.TeacherId)
            .GroupBy(a => new { a.ExamId, a.Exam.Title, CourseTitle = a.Exam.Course.Title })
            .Select(g => new PendingExamGradingDto(g.Key.ExamId, g.Key.Title, g.Key.CourseTitle, g.Count()))
            .ToListAsync(cancellationToken))
            .OrderByDescending(x => x.PendingAttemptsCount)
            .ToList();

        // تسليمات واجبات لسه مش Graded (يعني Submitted أو Late) - مجمّعة حسب الواجب
        var assignmentsNeedingGrading = (await _db.AssignmentSubmissions
            .Where(s => s.Status != SubmissionStatus.Graded && s.Assignment.Course.TeacherId == request.TeacherId)
            .GroupBy(s => new { s.AssignmentId, s.Assignment.Title, CourseTitle = s.Assignment.Course.Title })
            .Select(g => new PendingAssignmentGradingDto(g.Key.AssignmentId, g.Key.Title, g.Key.CourseTitle, g.Count()))
            .ToListAsync(cancellationToken))
            .OrderByDescending(x => x.PendingSubmissionsCount)
            .ToList();

        // أسئلة طلاب (على مستوى الدرس أو المادة) لسه مش متعلّمة كـ "متجاوب عليها" - مجمّعة حسب المادة
        var coursesWithUnansweredQuestions = (await _db.LessonQuestions
            .Where(q => !q.IsResolved && q.Course.TeacherId == request.TeacherId)
            .GroupBy(q => new { q.CourseId, q.Course.Title })
            .Select(g => new UnansweredQuestionsDto(g.Key.CourseId, g.Key.Title, g.Count()))
            .ToListAsync(cancellationToken))
            .OrderByDescending(x => x.UnansweredCount)
            .ToList();

        return new TeacherActionItemsDto(
            examsNeedingGrading.Sum(x => x.PendingAttemptsCount),
            assignmentsNeedingGrading.Sum(x => x.PendingSubmissionsCount),
            coursesWithUnansweredQuestions.Sum(x => x.UnansweredCount),
            examsNeedingGrading.Take(5).ToList(),
            assignmentsNeedingGrading.Take(5).ToList(),
            coursesWithUnansweredQuestions.Take(5).ToList());
    }
}
