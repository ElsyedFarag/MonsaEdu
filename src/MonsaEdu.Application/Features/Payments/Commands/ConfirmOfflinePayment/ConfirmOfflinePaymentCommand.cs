using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Payments.Commands.ConfirmPayment;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Payments.Commands.ConfirmOfflinePayment;

// لتأكيد عمليات الدفع اللي بتتم يدويًا (تحويل بنكي مثلًا) بعد ما الإدارة تتأكد من وصول الفلوس فعليًا،
// وطرق الدفع الأخرى لو حصل عطل مؤقت في بوابة الدفع. مسموح للإدارة بس، ومش بيتخطى فحص إن العملية Pending أصلًا
public record ConfirmOfflinePaymentCommand(int PaymentId, string ReferenceNote, bool Success) : IRequest<Unit>;

public class ConfirmOfflinePaymentCommandValidator : AbstractValidator<ConfirmOfflinePaymentCommand>
{
    public ConfirmOfflinePaymentCommandValidator()
    {
        RuleFor(x => x.ReferenceNote).NotEmpty();
    }
}

public class ConfirmOfflinePaymentCommandHandler : IRequestHandler<ConfirmOfflinePaymentCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly ISender _mediator;

    public ConfirmOfflinePaymentCommandHandler(IApplicationDbContext db, ISender mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task<Unit> Handle(ConfirmOfflinePaymentCommand request, CancellationToken cancellationToken)
    {
        var payment = await _db.Payments.FirstOrDefaultAsync(p => p.Id == request.PaymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Payment), request.PaymentId);

        if (payment.Method != PaymentMethod.BankTransfer)
            throw new ConflictException("التأكيد اليدوي متاح بس لعمليات التحويل البنكي.");

        await _mediator.Send(new ConfirmPaymentCommand(request.PaymentId, request.ReferenceNote, request.Success), cancellationToken);
        return Unit.Value;
    }
}
