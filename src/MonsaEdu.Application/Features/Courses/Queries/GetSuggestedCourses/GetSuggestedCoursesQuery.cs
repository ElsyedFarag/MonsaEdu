using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Courses.Queries.GetSuggestedCourses;

// "مواد مقترحة" للطالب بناءً على تاريخ اشتراكاته - مش استعلام فلترة عادي، ده توصية:
// 1) نرجّح المواد بنفس مادة/مرحلة اللي الطالب اشترك فيها قبل كده (Content-based)
// 2) نضيف إشارة تعاونية (Collaborative): مواد اشترك فيها طلاب تانيين ليهم نفس اهتمامات الطالب
// 3) لو الطالب لسه مالوش أي اشتراك سابق، بنرجع أكتر المواد رواجًا في مرحلته (Cold-start fallback)
public record GetSuggestedCoursesQuery(int StudentId, int Count = 10) : IRequest<List<SuggestedCourseDto>>;

// Reason: نص مختصر بيتعرض للطالب ليه المادة دي اتقترحت (شفافية بسيطة بدل "صندوق أسود")
public record SuggestedCourseDto(
    int Id, string Title, decimal Price, string? CoverImageUrl,
    string TeacherName, string SubjectName, string GradeName,
    double AverageRating, int ReviewsCount, string Reason);

public class GetSuggestedCoursesQueryHandler : IRequestHandler<GetSuggestedCoursesQuery, List<SuggestedCourseDto>>
{
    private readonly IApplicationDbContext _db;

    public GetSuggestedCoursesQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<SuggestedCourseDto>> Handle(GetSuggestedCoursesQuery request, CancellationToken cancellationToken)
    {
        var count = request.Count <= 0 ? 10 : request.Count;

        var student = await _db.Students
            .Where(s => s.Id == request.StudentId)
            .Select(s => new { s.GradeId })
            .FirstOrDefaultAsync(cancellationToken);

        if (student is null)
            return [];

        // كل المواد اللي الطالب اشترك فيها قبل كده (بأي حالة، حتى لو Expired - برضو بتدل على اهتمام)
        // بنستبعدها من الاقتراحات عشان معنى نقترح عليه حاجة مشترك فيها أصلًا
        var subscribedCourseIds = await _db.Subscriptions
            .Where(sub => sub.StudentId == request.StudentId)
            .Select(sub => sub.CourseId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (subscribedCourseIds.Count == 0)
            return await GetTrendingFallbackAsync(student.GradeId, count, cancellationToken);

        // وزن كل مادة دراسية (Subject) بعدد مرات اشتراك الطالب في مواد بنفس التخصص - كل ما التكرار
        // أعلى كل ما ده بيدل على اهتمام أقوى (مثلًا اشترك في 3 مواد رياضيات و1 فيزياء => الرياضيات أهم)
        var subjectWeights = await _db.Courses
            .Where(c => subscribedCourseIds.Contains(c.Id))
            .GroupBy(c => c.SubjectId)
            .Select(g => new { SubjectId = g.Key, Weight = g.Count() })
            .ToDictionaryAsync(x => x.SubjectId, x => x.Weight, cancellationToken);

        // الإشارة التعاونية: طلاب تانيين اشتركوا في نفس المواد اللي احنا مشتركين فيها (زملاء اهتمام)
        var peerStudentIds = await _db.Subscriptions
            .Where(sub => subscribedCourseIds.Contains(sub.CourseId) && sub.StudentId != request.StudentId)
            .Select(sub => sub.StudentId)
            .Distinct()
            .ToListAsync(cancellationToken);

        // مواد تانية اشترك فيها نفس الزملاء دول، مع عدد مرات التكرار كمقياس لقوة الإشارة
        // ("طلاب اشتركوا زيك، اشتركوا كمان في...")
        var collaborativeScores = peerStudentIds.Count == 0
            ? new Dictionary<int, int>()
            : await _db.Subscriptions
                .Where(sub => peerStudentIds.Contains(sub.StudentId) && !subscribedCourseIds.Contains(sub.CourseId))
                .GroupBy(sub => sub.CourseId)
                .Select(g => new { CourseId = g.Key, Count = g.Select(x => x.StudentId).Distinct().Count() })
                .ToDictionaryAsync(x => x.CourseId, x => x.Count, cancellationToken);

        var candidateSubjectIds = subjectWeights.Keys.ToList();
        var candidateCourseIds = collaborativeScores.Keys.ToList();

        // مرشحين الاقتراح = (مواد بنفس تخصصات اهتمام الطالب) ∪ (مواد جاية من الإشارة التعاونية)
        // مستبعدين المواد المشترك فيها أصلًا وغير المنشور والمحذوف منطقيًا
        var candidates = await _db.Courses
            .Include(c => c.Teacher).ThenInclude(t => t.User)
            .Include(c => c.Subject)
            .Include(c => c.Grade)
            .Where(c => c.IsPublished && !subscribedCourseIds.Contains(c.Id)
                && (candidateSubjectIds.Contains(c.SubjectId) || candidateCourseIds.Contains(c.Id)))
            .Select(c => new
            {
                c.Id, c.Title, c.Price, c.CoverImageUrl, c.SubjectId, c.GradeId,
                TeacherName = c.Teacher.User.FullName, SubjectName = c.Subject.Name, GradeName = c.Grade.Name,
                AverageRating = c.Reviews.Count == 0 ? 0 : Math.Round(c.Reviews.Average(r => (double)r.Rating), 1),
                ReviewsCount = c.Reviews.Count,
            })
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
            return await GetTrendingFallbackAsync(student.GradeId, count, cancellationToken);

        // الترتيب النهائي بيدمج الإشارتين: وزن التخصص (الأعلى تأثيرًا) + إشارة التعاون بين الطلاب
        // + بونص بسيط لو المادة في نفس مرحلة الطالب الدراسية + التقييم كعامل ترجيح ثانوي
        var ranked = candidates
            .Select(c =>
            {
                var subjectScore = subjectWeights.GetValueOrDefault(c.SubjectId, 0) * 3.0;
                var collaborativeScore = collaborativeScores.GetValueOrDefault(c.Id, 0) * 2.0;
                var gradeBonus = c.GradeId == student.GradeId ? 1.5 : 0;
                var ratingBonus = c.AverageRating * 0.5;

                var reason = subjectWeights.ContainsKey(c.SubjectId)
                    ? $"بناءً على اشتراكك في مواد {c.SubjectName}"
                    : "طلاب مشتركين في نفس مواد اهتمامك اشتركوا فيها كمان";

                return new
                {
                    Course = c,
                    Score = subjectScore + collaborativeScore + gradeBonus + ratingBonus,
                    Reason = reason,
                };
            })
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Course.ReviewsCount)
            .Take(count)
            .Select(x => new SuggestedCourseDto(
                x.Course.Id, x.Course.Title, x.Course.Price, x.Course.CoverImageUrl,
                x.Course.TeacherName, x.Course.SubjectName, x.Course.GradeName,
                x.Course.AverageRating, x.Course.ReviewsCount, x.Reason))
            .ToList();

        return ranked;
    }

    // Cold-start: طالب جديد لسه مالوش أي اشتراك، مفيش تاريخ نبني عليه توصية - بنرجعله
    // أكتر المواد المنشورة رواجًا (تقييم وعدد مراجعات) في نفس مرحلته الدراسية كبداية معقولة
    private async Task<List<SuggestedCourseDto>> GetTrendingFallbackAsync(int gradeId, int count, CancellationToken cancellationToken)
    {
        return await _db.Courses
            .Include(c => c.Teacher).ThenInclude(t => t.User)
            .Include(c => c.Subject)
            .Include(c => c.Grade)
            .Where(c => c.IsPublished && c.GradeId == gradeId)
            .Select(c => new
            {
                c.Id, c.Title, c.Price, c.CoverImageUrl,
                TeacherName = c.Teacher.User.FullName, SubjectName = c.Subject.Name, GradeName = c.Grade.Name,
                AverageRating = c.Reviews.Count == 0 ? 0 : Math.Round(c.Reviews.Average(r => (double)r.Rating), 1),
                ReviewsCount = c.Reviews.Count,
            })
            .OrderByDescending(c => c.AverageRating)
            .ThenByDescending(c => c.ReviewsCount)
            .Take(count)
            .Select(c => new SuggestedCourseDto(
                c.Id, c.Title, c.Price, c.CoverImageUrl, c.TeacherName, c.SubjectName, c.GradeName,
                c.AverageRating, c.ReviewsCount, "الأكثر رواجًا في مرحلتك الدراسية"))
            .ToListAsync(cancellationToken);
    }
}
