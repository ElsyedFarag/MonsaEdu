using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Lessons.Queries.GetCourseLessons;

// قائمة دروس مادة معينة - بتحدد لكل درس هل الطالب يقدر يشاهده (درس مجاني أو عنده اشتراك فعّال) ولا لأ
public record GetCourseLessonsQuery(int CourseId, int? StudentId = null) : IRequest<List<CourseLessonDto>>;

public record CourseLessonDto(
    int Id, string Title, int? DurationSeconds, int OrderIndex, bool IsFreePreview, bool CanWatch, bool IsCompleted);

public class GetCourseLessonsQueryHandler : IRequestHandler<GetCourseLessonsQuery, List<CourseLessonDto>>
{
    private readonly IApplicationDbContext _db;

    public GetCourseLessonsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<CourseLessonDto>> Handle(GetCourseLessonsQuery request, CancellationToken cancellationToken)
    {
        var lessons = await _db.Lessons
            .Where(l => l.CourseId == request.CourseId)
            .OrderBy(l => l.OrderIndex)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var hasActiveSubscription = request.StudentId.HasValue && await _db.Subscriptions.AnyAsync(s =>
            s.StudentId == request.StudentId &&
            s.CourseId == request.CourseId &&
            s.Status == SubscriptionStatus.Active &&
            s.StartDate <= now && s.EndDate >= now, cancellationToken);

        // بنجيب أي دروس اتكمّلت بالفعل للطالب ده في المادة دي (لو كان طالب أصلًا) عشان نعلّمها في القائمة
        var completedLessonIds = request.StudentId.HasValue
            ? (await _db.LessonProgresses
                .Where(p => p.StudentId == request.StudentId && p.Lesson.CourseId == request.CourseId && p.IsCompleted)
                .Select(p => p.LessonId)
                .ToListAsync(cancellationToken)).ToHashSet()
            : new HashSet<int>();

        return lessons.Select(l => new CourseLessonDto(
            l.Id, l.Title, l.DurationSeconds, l.OrderIndex, l.IsFreePreview,
            l.IsFreePreview || hasActiveSubscription, completedLessonIds.Contains(l.Id))).ToList();
    }
}
