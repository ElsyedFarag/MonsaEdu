using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Payments.Queries.GetTeacherEarnings;

public record GetTeacherEarningsQuery(int TeacherId) : IRequest<TeacherEarningsDto>;

public record TeacherEarningsDto(decimal WalletBalance, decimal TotalEarnings, decimal PendingWithdrawals);

public class GetTeacherEarningsQueryHandler : IRequestHandler<GetTeacherEarningsQuery, TeacherEarningsDto>
{
    private readonly IApplicationDbContext _db;

    public GetTeacherEarningsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<TeacherEarningsDto> Handle(GetTeacherEarningsQuery request, CancellationToken cancellationToken)
    {
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.Id == request.TeacherId, cancellationToken)
            ?? throw new NotFoundException(nameof(Teacher), request.TeacherId);

        var pending = await _db.WithdrawRequests
            .Where(w => w.TeacherId == request.TeacherId && w.Status == Domain.Enums.WithdrawStatus.Pending)
            .SumAsync(w => w.Amount, cancellationToken);

        return new TeacherEarningsDto(teacher.WalletBalance, teacher.TotalEarnings, pending);
    }
}
