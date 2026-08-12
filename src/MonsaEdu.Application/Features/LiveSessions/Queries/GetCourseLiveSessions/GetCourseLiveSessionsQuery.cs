using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.LiveSessions.Queries.GetCourseLiveSessions;

public record GetCourseLiveSessionsQuery(int CourseId) : IRequest<List<LiveSessionListItemDto>>;

public record LiveSessionListItemDto(
    int Id, string Title, string Provider, DateTime ScheduledAt, int? DurationMinutes,
    LiveSessionStatus Status, string? RecordingUrl);

// بيتطلب تسجيل دخول (مفروض من الكونترولر بـ [Authorize])، وبيتأكد كمان إن مين اللي طالب البيانات
// إما مدرّس الكورس نفسه، أو أدمن، أو طالب عنده اشتراك فعّال في الكورس - عشان رابط تسجيل الحصة
// (RecordingUrl) محتوى مدفوع ومينفعش يتسرّب لغير المصرح لهم بيه
public class GetCourseLiveSessionsQueryHandler : IRequestHandler<GetCourseLiveSessionsQuery, List<LiveSessionListItemDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public GetCourseLiveSessionsQueryHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<List<LiveSessionListItemDto>> Handle(GetCourseLiveSessionsQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedAccessException("يجب تسجيل الدخول.");
        var roles = _currentUser.Roles;

        var isAdmin = roles.Contains("Admin") || roles.Contains("SuperAdmin");

        var isOwningTeacher = !isAdmin && await _db.Courses
            .AnyAsync(c => c.Id == request.CourseId && c.Teacher.UserId == userId, cancellationToken);

        var hasActiveSubscription = !isAdmin && !isOwningTeacher && await _db.Subscriptions.AnyAsync(s =>
            s.Student.UserId == userId &&
            s.CourseId == request.CourseId &&
            s.Status == SubscriptionStatus.Active &&
            s.StartDate <= DateTime.UtcNow && s.EndDate >= DateTime.UtcNow, cancellationToken);

        if (!isAdmin && !isOwningTeacher && !hasActiveSubscription)
            throw new ForbiddenAccessException();

        return await _db.LiveSessions
            .Where(s => s.CourseId == request.CourseId)
            .OrderByDescending(s => s.ScheduledAt)
            .Select(s => new LiveSessionListItemDto(
                s.Id, s.Title, s.Provider, s.ScheduledAt, s.DurationMinutes, s.Status, s.RecordingUrl))
            .ToListAsync(cancellationToken);
    }
}
