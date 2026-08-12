using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Lessons.Queries.GetLessonForWatch;

// جلب فيديو الدرس للمشاهدة. الطالب لازم يكون الدرس مجاني للمعاينة أو عنده اشتراك فعّال في المادة.
// المدرّس مسموحله لو هو مالك الكورس (معاينة من غير اشتراك)، والأدمن/السوبر أدمن مسموحله دايمًا (مراجعة/إشراف على المحتوى)
public record GetLessonForWatchQuery(int LessonId, int? StudentId, int? TeacherId, bool IsPrivilegedStaff) : IRequest<LessonWatchDto>;

public record LessonWatchDto(
    int Id, string Title, string? VideoUrl, int? DurationSeconds, bool IsFreePreview,
    int CourseId, string CourseTitle, int? PreviousLessonId, int? NextLessonId, List<LessonWatchFileDto> Files,
    int LastPositionSeconds, bool IsCompleted);

public record LessonWatchFileDto(int Id, string FileUrl, string? FileName, string? FileType);

public class GetLessonForWatchQueryHandler : IRequestHandler<GetLessonForWatchQuery, LessonWatchDto>
{
    private readonly IApplicationDbContext _db;

    public GetLessonForWatchQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<LessonWatchDto> Handle(GetLessonForWatchQuery request, CancellationToken cancellationToken)
    {
        var lesson = await _db.Lessons
            .Include(l => l.Course)
            .Include(l => l.Files)
            .FirstOrDefaultAsync(l => l.Id == request.LessonId, cancellationToken)
            ?? throw new NotFoundException(nameof(Lesson), request.LessonId);

        // الأدمن/السوبر أدمن يشوف أي درس دايمًا. المدرّس يشوف بس دروس الكورسات بتاعته من غير حاجة لاشتراك.
        // غير كده (طالب)، لازم الدرس يكون مجاني للمعاينة أو يكون عنده اشتراك فعّال في المادة
        var isOwningTeacher = request.TeacherId is not null && lesson.Course.TeacherId == request.TeacherId;

        if (!request.IsPrivilegedStaff && !isOwningTeacher && !lesson.IsFreePreview)
        {
            var now = DateTime.UtcNow;
            var hasActiveSubscription = request.StudentId is not null && await _db.Subscriptions.AnyAsync(s =>
                s.StudentId == request.StudentId &&
                s.CourseId == lesson.CourseId &&
                s.Status == SubscriptionStatus.Active &&
                s.StartDate <= now && s.EndDate >= now, cancellationToken);

            if (!hasActiveSubscription)
                throw new ForbiddenAccessException();
        }

        var siblingLessons = await _db.Lessons
            .Where(l => l.CourseId == lesson.CourseId)
            .OrderBy(l => l.OrderIndex)
            .Select(l => l.Id)
            .ToListAsync(cancellationToken);

        var currentIndex = siblingLessons.IndexOf(lesson.Id);
        int? previousId = currentIndex > 0 ? siblingLessons[currentIndex - 1] : null;
        int? nextId = currentIndex >= 0 && currentIndex < siblingLessons.Count - 1 ? siblingLessons[currentIndex + 1] : null;

        var lastPositionSeconds = 0;
        var isCompleted = false;
        if (request.StudentId is not null)
        {
            var progress = await _db.LessonProgresses.FirstOrDefaultAsync(
                p => p.StudentId == request.StudentId && p.LessonId == lesson.Id, cancellationToken);
            lastPositionSeconds = progress?.LastPositionSeconds ?? 0;
            isCompleted = progress?.IsCompleted ?? false;
        }

        return new LessonWatchDto(
            lesson.Id, lesson.Title, lesson.VideoUrl, lesson.DurationSeconds, lesson.IsFreePreview,
            lesson.CourseId, lesson.Course.Title, previousId, nextId,
            lesson.Files.Select(f => new LessonWatchFileDto(f.Id, f.FileUrl, f.FileName, f.FileType)).ToList(),
            lastPositionSeconds, isCompleted);
    }
}
