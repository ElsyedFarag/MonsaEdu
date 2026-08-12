using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Admin.Queries.GetPendingTeachers;

public record GetPendingTeachersQuery : IRequest<List<PendingTeacherDto>>;

public record PendingTeacherDto(int TeacherId, string FullName, string? Email, string? Phone, string? Bio, DateTime RegisteredAt);

public class GetPendingTeachersQueryHandler : IRequestHandler<GetPendingTeachersQuery, List<PendingTeacherDto>>
{
    private readonly IApplicationDbContext _db;

    public GetPendingTeachersQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<PendingTeacherDto>> Handle(GetPendingTeachersQuery request, CancellationToken cancellationToken)
    {
        return await _db.Teachers
            .Include(t => t.User)
            .Where(t => !t.IsApproved)
            .OrderBy(t => t.CreatedAt)
            .Select(t => new PendingTeacherDto(t.Id, t.User.FullName, t.User.Email, t.User.Phone, t.Bio, t.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
