using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Payments.Queries.GetStudentPayments;

public record GetStudentPaymentsQuery(int UserId) : IRequest<List<PaymentHistoryItemDto>>;

public record PaymentHistoryItemDto(
    int Id, decimal Amount, PaymentMethod Method, PaymentStatus Status, string? InvoiceNumber, DateTime CreatedAt,
    DateTime? RefundedAt, string? RefundReason);

public class GetStudentPaymentsQueryHandler : IRequestHandler<GetStudentPaymentsQuery, List<PaymentHistoryItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetStudentPaymentsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<PaymentHistoryItemDto>> Handle(GetStudentPaymentsQuery request, CancellationToken cancellationToken)
    {
        return await _db.Payments
            .Where(p => p.UserId == request.UserId)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new PaymentHistoryItemDto(
                p.Id, p.Amount, p.Method, p.Status, p.Invoice != null ? p.Invoice.InvoiceNumber : null, p.CreatedAt,
                p.RefundedAt, p.RefundReason))
            .ToListAsync(cancellationToken);
    }
}
