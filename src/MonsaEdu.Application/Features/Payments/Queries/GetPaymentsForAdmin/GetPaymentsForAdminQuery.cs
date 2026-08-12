using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Payments.Queries.GetPaymentsForAdmin;

// قائمة كل عمليات الدفع للإدارة (PermissionCodes.PaymentsManage) - أساسًا عشان تأكيد التحويلات
// البنكية المعلّقة (Pending + BankTransfer) واسترجاع العمليات الناجحة (Refund). بترجع آخر 200
// عملية بترتيب الأحدث أولًا - مفيش داعي لصفحات (Pagination) كاملة حاليًا لحجم البيانات المتوقع
public record GetPaymentsForAdminQuery(PaymentStatus? Status) : IRequest<List<AdminPaymentItemDto>>;

public record AdminPaymentItemDto(
    int Id, string StudentName, string? CourseTitle, decimal Amount, PaymentMethod Method,
    PaymentStatus Status, string? TransactionRef, DateTime CreatedAt, DateTime? RefundedAt, string? RefundReason);

public class GetPaymentsForAdminQueryHandler : IRequestHandler<GetPaymentsForAdminQuery, List<AdminPaymentItemDto>>
{
    private readonly IApplicationDbContext _db;

    public GetPaymentsForAdminQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<AdminPaymentItemDto>> Handle(GetPaymentsForAdminQuery request, CancellationToken cancellationToken)
    {
        var query = _db.Payments.AsQueryable();
        if (request.Status.HasValue)
            query = query.Where(p => p.Status == request.Status);

        return await query
            .OrderByDescending(p => p.CreatedAt)
            .Take(200)
            .Select(p => new AdminPaymentItemDto(
                p.Id, p.User.FullName, p.Course != null ? p.Course.Title : null, p.Amount, p.Method,
                p.Status, p.TransactionRef, p.CreatedAt, p.RefundedAt, p.RefundReason))
            .ToListAsync(cancellationToken);
    }
}
