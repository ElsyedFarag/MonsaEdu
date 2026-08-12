using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Payments.Commands.ProcessWithdraw;

// موافقة/رفض الإدارة على طلب سحب
public record ProcessWithdrawCommand(int WithdrawRequestId, WithdrawStatus NewStatus) : IRequest<Unit>;

public class ProcessWithdrawCommandValidator : AbstractValidator<ProcessWithdrawCommand>
{
    public ProcessWithdrawCommandValidator()
    {
        RuleFor(x => x.NewStatus).Must(s => s is WithdrawStatus.Approved or WithdrawStatus.Rejected or WithdrawStatus.Paid);
    }
}

public class ProcessWithdrawCommandHandler : IRequestHandler<ProcessWithdrawCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public ProcessWithdrawCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(ProcessWithdrawCommand request, CancellationToken cancellationToken)
    {
        var withdraw = await _db.WithdrawRequests
            .Include(w => w.Teacher)
            .FirstOrDefaultAsync(w => w.Id == request.WithdrawRequestId, cancellationToken)
            ?? throw new NotFoundException("WithdrawRequest", request.WithdrawRequestId);

        if (withdraw.Status != WithdrawStatus.Pending)
            throw new ConflictException("تم معالجة هذا الطلب من قبل.");

        // لو اتراوض، يرجع المبلغ المحجوز لمحفظة المدرس
        if (request.NewStatus == WithdrawStatus.Rejected)
            withdraw.Teacher.WalletBalance += withdraw.Amount;

        withdraw.Status = request.NewStatus;
        withdraw.ProcessedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
