using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Parents.Commands.RequestParentStudentLink;

// ولي الأمر بيطلب ربط حسابه بابنه عن طريق رقم هاتف الطالب المسجل - الطلب بيفضل معلّق
// لحد ما الإدارة توافق عليه (راجع ApproveParentStudentLinkCommand في وحدة الإدارة)
public record RequestParentStudentLinkCommand(int ParentId, string StudentPhone) : IRequest<int>;

public class RequestParentStudentLinkCommandValidator : AbstractValidator<RequestParentStudentLinkCommand>
{
    public RequestParentStudentLinkCommandValidator()
    {
        RuleFor(x => x.StudentPhone).NotEmpty();
    }
}

public class RequestParentStudentLinkCommandHandler : IRequestHandler<RequestParentStudentLinkCommand, int>
{
    private readonly IApplicationDbContext _db;

    public RequestParentStudentLinkCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(RequestParentStudentLinkCommand request, CancellationToken cancellationToken)
    {
        var student = await _db.Students
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.User.Phone == request.StudentPhone, cancellationToken)
            ?? throw new NotFoundException("Student", request.StudentPhone);

        var existingLink = await _db.ParentStudentLinks.FirstOrDefaultAsync(l =>
            l.ParentId == request.ParentId && l.StudentId == student.Id, cancellationToken);

        if (existingLink is not null)
        {
            if (existingLink.Status == LinkStatus.Approved)
                throw new ConflictException("الحساب مربوط بهذا الطالب بالفعل.");
            if (existingLink.Status == LinkStatus.Pending)
                throw new ConflictException("يوجد طلب ربط معلّق بالفعل لهذا الطالب.");

            // كان مرفوض قبل كده - نسمح بإعادة المحاولة
            existingLink.Status = LinkStatus.Pending;
            await _db.SaveChangesAsync(cancellationToken);
            return existingLink.Id;
        }

        var link = new ParentStudentLink
        {
            ParentId = request.ParentId,
            StudentId = student.Id,
            Status = LinkStatus.Pending
        };

        _db.ParentStudentLinks.Add(link);
        await _db.SaveChangesAsync(cancellationToken);

        return link.Id;
    }
}
