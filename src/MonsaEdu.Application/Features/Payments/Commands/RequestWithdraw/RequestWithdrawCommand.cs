using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Payments.Commands.RequestWithdraw;

// طلب سحب رصيد المحفظة من المدرس
public record RequestWithdrawCommand(int TeacherId, decimal Amount, string Method, string AccountDetails) : IRequest<int>;

public class RequestWithdrawCommandValidator : AbstractValidator<RequestWithdrawCommand>
{
    public RequestWithdrawCommandValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Method).NotEmpty();
        RuleFor(x => x.AccountDetails).NotEmpty();
    }
}

public class RequestWithdrawCommandHandler : IRequestHandler<RequestWithdrawCommand, int>
{
    private readonly IApplicationDbContext _db;

    public RequestWithdrawCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(RequestWithdrawCommand request, CancellationToken cancellationToken)
    {
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.Id == request.TeacherId, cancellationToken)
            ?? throw new NotFoundException(nameof(Teacher), request.TeacherId);

        if (teacher.WalletBalance < request.Amount)
            throw new ConflictException("رصيد المحفظة غير كافٍ لإتمام هذا الطلب.");

        var withdrawRequest = new WithdrawRequest
        {
            TeacherId = request.TeacherId,
            Amount = request.Amount,
            Method = request.Method,
            AccountDetails = request.AccountDetails
        };

        // بيتم حجز المبلغ فورًا من الرصيد المتاح لحد ما يتوافق عليه الإدارة
        teacher.WalletBalance -= request.Amount;

        _db.WithdrawRequests.Add(withdrawRequest);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // حصل تعديل تاني على رصيد نفس المدرس (RowVersion - راجع TeacherConcurrencyConfiguration)
            // في نفس اللحظة (طلب سحب مزدوج، أو عملية دفع اتأكدت في نفس الوقت) - نرفض الطلب بأمان
            // بدل ما نسمح بسحب رصيد أكتر من المتاح فعليًا.
            throw new ConflictException("حصل تعديل على رصيد محفظتك في نفس اللحظة، من فضلك أعد المحاولة.");
        }

        return withdrawRequest.Id;
    }
}
