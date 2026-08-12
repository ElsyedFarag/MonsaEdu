using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Admin.Commands.ApproveParentStudentLink;

// موافقة/رفض ربط ولي الأمر بحساب الطالب (بديل: ممكن يتحول لموافقة الطالب نفسه لاحقًا بدل الإدارة)
public record ApproveParentStudentLinkCommand(int LinkId, bool Approve) : IRequest<Unit>;

public class ApproveParentStudentLinkCommandHandler : IRequestHandler<ApproveParentStudentLinkCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public ApproveParentStudentLinkCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(ApproveParentStudentLinkCommand request, CancellationToken cancellationToken)
    {
        var link = await _db.ParentStudentLinks.FirstOrDefaultAsync(l => l.Id == request.LinkId, cancellationToken)
            ?? throw new NotFoundException(nameof(ParentStudentLink), request.LinkId);

        link.Status = request.Approve ? LinkStatus.Approved : LinkStatus.Rejected;
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
