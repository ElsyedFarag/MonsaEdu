using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Payments.Queries.GetWithdrawRequests;

// للإدارة: عرض كل طلبات السحب (اختياريًا مفلترة بالحالة)
public record GetWithdrawRequestsQuery(WithdrawStatus? Status) : IRequest<List<WithdrawRequestItemDto>>;

public record WithdrawRequestItemDto(int Id, int TeacherId, string TeacherName, decimal Amount, string? Method, WithdrawStatus Status, DateTime RequestedAt);

public class GetWithdrawRequestsQueryHandler : IRequestHandler<GetWithdrawRequestsQuery, List<WithdrawRequestItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetWithdrawRequestsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<WithdrawRequestItemDto>> Handle(GetWithdrawRequestsQuery request, CancellationToken cancellationToken)
    {
        var query = _db.WithdrawRequests.Include(w => w.Teacher).ThenInclude(t => t.User).AsQueryable();

        if (request.Status.HasValue)
            query = query.Where(w => w.Status == request.Status);

        return await query
            .OrderByDescending(w => w.CreatedAt)
            .Select(w => new WithdrawRequestItemDto(
                w.Id, w.TeacherId, w.Teacher.User.FullName, w.Amount, w.Method, w.Status, w.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
