using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Payments.Queries.GetPaymentStatus;

// بيستخدمها الفرونت اند للسؤال الدوري (Polling) عن حالة الدفع بعد رجوع المستخدم من صفحة بوابة الدفع،
// لحد ما الـ Webhook يوصل من البوابة ويأكد العملية فعليًا
public record GetPaymentStatusQuery(int PaymentId, int UserId) : IRequest<PaymentStatusDto>;

public record PaymentStatusDto(int Id, PaymentStatus Status, int? CourseId);

public class GetPaymentStatusQueryHandler : IRequestHandler<GetPaymentStatusQuery, PaymentStatusDto>
{
    private readonly IApplicationDbContext _db;

    public GetPaymentStatusQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PaymentStatusDto> Handle(GetPaymentStatusQuery request, CancellationToken cancellationToken)
    {
        var payment = await _db.Payments.FirstOrDefaultAsync(p => p.Id == request.PaymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Payment), request.PaymentId);

        if (payment.UserId != request.UserId)
            throw new ForbiddenAccessException();

        return new PaymentStatusDto(payment.Id, payment.Status, payment.CourseId);
    }
}
