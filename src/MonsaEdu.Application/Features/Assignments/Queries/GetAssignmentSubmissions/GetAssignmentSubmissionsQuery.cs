using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Assignments.Queries.GetAssignmentSubmissions;

// للمدرس: عرض كل تسليمات الطلاب لواجب معين عشان يصححها - لازم يكون هو مدرس الواجب نفسه
public record GetAssignmentSubmissionsQuery(int AssignmentId, int TeacherId) : IRequest<List<SubmissionListItemDto>>;

public record SubmissionListItemDto(
    int SubmissionId, int StudentId, string StudentName, DateTime SubmittedAt,
    SubmissionStatus Status, decimal? Marks, string? FileUrl);

public class GetAssignmentSubmissionsQueryHandler : IRequestHandler<GetAssignmentSubmissionsQuery, List<SubmissionListItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetAssignmentSubmissionsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<SubmissionListItemDto>> Handle(GetAssignmentSubmissionsQuery request, CancellationToken cancellationToken)
    {
        var ownsAssignment = await _db.Assignments
            .AnyAsync(a => a.Id == request.AssignmentId && a.TeacherId == request.TeacherId, cancellationToken);
        if (!ownsAssignment)
            throw new ForbiddenAccessException();

        return await _db.AssignmentSubmissions
            .Include(s => s.Student).ThenInclude(st => st.User)
            .Where(s => s.AssignmentId == request.AssignmentId)
            .OrderByDescending(s => s.SubmittedAt)
            .Select(s => new SubmissionListItemDto(
                s.Id, s.StudentId, s.Student.User.FullName, s.SubmittedAt, s.Status, s.Marks, s.FileUrl))
            .ToListAsync(cancellationToken);
    }
}
