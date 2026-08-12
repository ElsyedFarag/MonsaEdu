using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Courses.Queries.GetMySubscriptions;

// المواد اللي الطالب مشترك فيها فعليًا (مش كل مواد المنصة)
public record GetMySubscriptionsQuery(int StudentId) : IRequest<List<MySubscriptionDto>>;

// NextLessonId: أول درس لسه مكملوش بترتيب المادة (أو أول درس على الإطلاق لو لسه مبدأش)،
// مستخدم في زرار "استكمل من حيث ما وقفت" بالفرونت اند - null يعني المادة خلصت بالكامل
// (كل دروسها مكتملة) أو مفيش دروس فيها أصلًا لحد دلوقتي
public record MySubscriptionDto(
    int CourseId, string Title, string? CoverImageUrl, string TeacherName, string SubjectName,
    DateTime EndDate, SubscriptionStatus Status,
    int TotalLessons, int CompletedLessons, double CompletionPercentage,
    int? NextLessonId, string? NextLessonTitle);

public class GetMySubscriptionsQueryHandler : IRequestHandler<GetMySubscriptionsQuery, List<MySubscriptionDto>>
{
    private readonly IApplicationDbContext _db;

    public GetMySubscriptionsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<MySubscriptionDto>> Handle(GetMySubscriptionsQuery request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        var subscriptions = await _db.Subscriptions
            .Include(s => s.Course).ThenInclude(c => c.Teacher).ThenInclude(t => t.User)
            .Include(s => s.Course).ThenInclude(c => c.Subject)
            .Where(s => s.StudentId == request.StudentId)
            .OrderByDescending(s => s.Status == SubscriptionStatus.Active && s.EndDate >= now)
            .ThenByDescending(s => s.EndDate)
            .Select(s => new
            {
                s.CourseId, s.Course.Title, s.Course.CoverImageUrl, TeacherName = s.Course.Teacher.User.FullName,
                SubjectName = s.Course.Subject.Name, s.EndDate, s.Status,
            })
            .ToListAsync(cancellationToken);

        if (subscriptions.Count == 0)
            return [];

        var courseIds = subscriptions.Select(s => s.CourseId).ToList();

        // كل الدروس بترتيبها لكل المواد المشترك فيها الطالب - استعلام واحد بدل واحد لكل مادة
        var lessonsByCourse = await _db.Lessons
            .Where(l => courseIds.Contains(l.CourseId))
            .OrderBy(l => l.OrderIndex)
            .Select(l => new { l.Id, l.CourseId, l.Title })
            .ToListAsync(cancellationToken);

        var lessonIds = lessonsByCourse.Select(l => l.Id).ToList();

        // بس الدروس المكتملة فعليًا (Id) لتحديد أول درس لسه مكملوش بسرعة من غير Join تاني بالقاعدة
        var completedLessonIds = (await _db.LessonProgresses
            .Where(p => p.StudentId == request.StudentId && p.IsCompleted && lessonIds.Contains(p.LessonId))
            .Select(p => p.LessonId)
            .ToListAsync(cancellationToken)).ToHashSet();

        var lessonsLookup = lessonsByCourse.GroupBy(l => l.CourseId).ToDictionary(g => g.Key, g => g.ToList());

        return subscriptions.Select(s =>
        {
            lessonsLookup.TryGetValue(s.CourseId, out var lessons);
            lessons ??= [];
            var completedCount = lessons.Count(l => completedLessonIds.Contains(l.Id));
            var percentage = lessons.Count == 0 ? 0 : Math.Round(completedCount * 100.0 / lessons.Count, 1);
            var nextLesson = lessons.FirstOrDefault(l => !completedLessonIds.Contains(l.Id));

            return new MySubscriptionDto(
                s.CourseId, s.Title, s.CoverImageUrl, s.TeacherName, s.SubjectName, s.EndDate, s.Status,
                lessons.Count, completedCount, percentage, nextLesson?.Id, nextLesson?.Title);
        }).ToList();
    }
}
