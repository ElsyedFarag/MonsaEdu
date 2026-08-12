using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Admin.Commands.ApproveTeacher;

// اعتماد أو رفض حساب مدرس جديد - المدرس مينفعش ينشئ مواد إلا بعد الاعتماد (راجع CreateCourseCommandHandler)
public record ApproveTeacherCommand(int TeacherId, bool Approve, int PerformedByAdminId) : IRequest<Unit>;

public class ApproveTeacherCommandHandler : IRequestHandler<ApproveTeacherCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public ApproveTeacherCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(ApproveTeacherCommand request, CancellationToken cancellationToken)
    {
        var teacher = await _db.Teachers.FirstOrDefaultAsync(t => t.Id == request.TeacherId, cancellationToken)
            ?? throw new NotFoundException(nameof(Teacher), request.TeacherId);

        teacher.IsApproved = request.Approve;
        teacher.ApprovedAt = request.Approve ? DateTime.UtcNow : null;

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = request.PerformedByAdminId,
            Action = request.Approve ? "ApproveTeacher" : "RejectTeacher",
            EntityName = nameof(Teacher),
            EntityId = teacher.Id
        });

        await _db.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}
