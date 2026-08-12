using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Assignments.Queries.GetCourseAssignments;

public record GetCourseAssignmentsQuery(int CourseId) : IRequest<List<AssignmentListItemDto>>;

public record AssignmentListItemDto(int Id, string Title, DateTime DueDate, decimal? MaxMarks, int SubmissionsCount);

// بيتطلب تسجيل دخول (مفروض من الكونترولر بـ [Authorize])، وبيتأكد إن الطالب لازم يكون عنده
// اشتراك فعّال في الكورس (أو يكون مدرّس الكورس/أدمن) قبل ما يشوف قائمة واجباته
public class GetCourseAssignmentsQueryHandler : IRequestHandler<GetCourseAssignmentsQuery, List<AssignmentListItemDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public GetCourseAssignmentsQueryHandler(IApplicationDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<List<AssignmentListItemDto>> Handle(GetCourseAssignmentsQuery request, CancellationToken cancellationToken)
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

        return await _db.Assignments
            .Where(a => a.CourseId == request.CourseId)
            .OrderByDescending(a => a.DueDate)
            .Select(a => new AssignmentListItemDto(
                a.Id, a.Title, a.DueDate, a.MaxMarks,
                _db.AssignmentSubmissions.Count(s => s.AssignmentId == a.Id)))
            .ToListAsync(cancellationToken);
    }
}
