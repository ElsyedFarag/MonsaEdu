using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Caching;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Admin.Commands.CreateSubject;

public record CreateSubjectCommand(string Name, int GradeId) : IRequest<int>, ICacheInvalidatingCommand
{
    public string[] CacheKeysToInvalidate => ["lookups:subjects:*"];
}

public class CreateSubjectCommandValidator : AbstractValidator<CreateSubjectCommand>
{
    public CreateSubjectCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.GradeId).GreaterThan(0);
    }
}

public class CreateSubjectCommandHandler : IRequestHandler<CreateSubjectCommand, int>
{
    private readonly IApplicationDbContext _db;

    public CreateSubjectCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(CreateSubjectCommand request, CancellationToken cancellationToken)
    {
        var gradeExists = await _db.Grades.AnyAsync(g => g.Id == request.GradeId, cancellationToken);
        if (!gradeExists)
            throw new NotFoundException(nameof(Grade), request.GradeId);

        var subject = new Subject { Name = request.Name, GradeId = request.GradeId };
        _db.Subjects.Add(subject);
        await _db.SaveChangesAsync(cancellationToken);

        return subject.Id;
    }
}
