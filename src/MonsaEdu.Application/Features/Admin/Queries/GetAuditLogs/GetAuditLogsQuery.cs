using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Admin.Queries.GetAuditLogs;

public record GetAuditLogsQuery(string? EntityName, int Page = 1, int PageSize = 50) : IRequest<List<AuditLogItemDto>>;

public record AuditLogItemDto(int Id, int? UserId, string Action, string? EntityName, int? EntityId, DateTime CreatedAt);

public class GetAuditLogsQueryHandler : IRequestHandler<GetAuditLogsQuery, List<AuditLogItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetAuditLogsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<AuditLogItemDto>> Handle(GetAuditLogsQuery request, CancellationToken cancellationToken)
    {
        var query = _db.AuditLogs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(request.EntityName))
            query = query.Where(a => a.EntityName == request.EntityName);

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(a => new AuditLogItemDto(a.Id, a.UserId, a.Action, a.EntityName, a.EntityId, a.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
