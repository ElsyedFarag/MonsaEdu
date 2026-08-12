using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Admin.Commands.DeleteSubject;

public record DeleteSubjectCommand(int Id) : IRequest<Unit>, ICacheInvalidatingCommand
{
    public string[] CacheKeysToInvalidate => ["lookups:subjects:*"];
}

public class DeleteSubjectCommandHandler : IRequestHandler<DeleteSubjectCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public DeleteSubjectCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(DeleteSubjectCommand request, CancellationToken cancellationToken)
    {
        var subject = await _db.Subjects.FirstOrDefaultAsync(s => s.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Subject), request.Id);

        var hasCourses = await _db.Courses.AnyAsync(c => c.SubjectId == request.Id, cancellationToken);
        if (hasCourses)
            throw new ConflictException("لا يمكن حذف المادة لوجود كورسات مرتبطة بيها.");

        _db.Subjects.Remove(subject);
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
