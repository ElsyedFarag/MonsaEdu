using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Admin.Queries.GetPendingParentLinks;

public record GetPendingParentLinksQuery : IRequest<List<PendingParentLinkDto>>;

public record PendingParentLinkDto(int LinkId, string ParentName, string StudentName, DateTime RequestedAt);

public class GetPendingParentLinksQueryHandler : IRequestHandler<GetPendingParentLinksQuery, List<PendingParentLinkDto>>
{
    private readonly IApplicationDbContext _db;

    public GetPendingParentLinksQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<PendingParentLinkDto>> Handle(GetPendingParentLinksQuery request, CancellationToken cancellationToken)
    {
        return await _db.ParentStudentLinks
            .Include(l => l.Parent).ThenInclude(p => p.User)
            .Include(l => l.Student).ThenInclude(s => s.User)
            .Where(l => l.Status == Domain.Enums.LinkStatus.Pending)
            .OrderBy(l => l.CreatedAt)
            .Select(l => new PendingParentLinkDto(l.Id, l.Parent.User.FullName, l.Student.User.FullName, l.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
