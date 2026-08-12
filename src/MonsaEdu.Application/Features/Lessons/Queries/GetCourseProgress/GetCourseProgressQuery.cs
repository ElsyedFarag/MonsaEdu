using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Lessons.Queries.GetCourseProgress;

// نسبة إتمام الطالب لمادة معيّنة - كل دروس المادة مع حالة كل درس (مكتمل/آخر نقطة توقف)،
// بالإضافة لنسبة الإتمام الإجمالية. مفيدة لعرض شريط تقدم في صفحة المادة وقائمة "✓" جنب كل درس مكتمل
public record GetCourseProgressQuery(int CourseId, int StudentId) : IRequest<CourseProgressDto>;

public record CourseProgressDto(
    int CourseId, int TotalLessons, int CompletedLessons, double CompletionPercentage,
    List<LessonProgressItemDto> Lessons);

public record LessonProgressItemDto(
    int LessonId, string Title, int OrderIndex, bool IsCompleted, int LastPositionSeconds, int? DurationSeconds);

public class GetCourseProgressQueryHandler : IRequestHandler<GetCourseProgressQuery, CourseProgressDto>
{
    private readonly IApplicationDbContext _db;

    public GetCourseProgressQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<CourseProgressDto> Handle(GetCourseProgressQuery request, CancellationToken cancellationToken)
    {
        var lessons = await _db.Lessons
            .Where(l => l.CourseId == request.CourseId)
            .OrderBy(l => l.OrderIndex)
            .Select(l => new { l.Id, l.Title, l.OrderIndex, l.DurationSeconds })
            .ToListAsync(cancellationToken);

        var progressByLessonId = await _db.LessonProgresses
            .Where(p => p.StudentId == request.StudentId && p.Lesson.CourseId == request.CourseId)
            .ToDictionaryAsync(p => p.LessonId, cancellationToken);

        var items = lessons.Select(l =>
        {
            progressByLessonId.TryGetValue(l.Id, out var progress);
            return new LessonProgressItemDto(
                l.Id, l.Title, l.OrderIndex,
                progress?.IsCompleted ?? false, progress?.LastPositionSeconds ?? 0, l.DurationSeconds);
        }).ToList();

        var completedCount = items.Count(i => i.IsCompleted);
        var percentage = items.Count == 0 ? 0 : Math.Round(completedCount * 100.0 / items.Count, 1);

        return new CourseProgressDto(request.CourseId, items.Count, completedCount, percentage, items);
    }
}
