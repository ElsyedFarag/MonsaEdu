using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Admin.Commands.UpdateSubject;

public record UpdateSubjectCommand(int Id, string Name, int GradeId) : IRequest<Unit>;

public class UpdateSubjectCommandValidator : AbstractValidator<UpdateSubjectCommand>
{
    public UpdateSubjectCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.GradeId).GreaterThan(0);
    }
}

public class UpdateSubjectCommandHandler : IRequestHandler<UpdateSubjectCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public UpdateSubjectCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(UpdateSubjectCommand request, CancellationToken cancellationToken)
    {
        var subject = await _db.Subjects.FirstOrDefaultAsync(s => s.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Subject), request.Id);

        var gradeExists = await _db.Grades.AnyAsync(g => g.Id == request.GradeId, cancellationToken);
        if (!gradeExists)
            throw new NotFoundException(nameof(Grade), request.GradeId);

        subject.Name = request.Name;
        subject.GradeId = request.GradeId;
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
