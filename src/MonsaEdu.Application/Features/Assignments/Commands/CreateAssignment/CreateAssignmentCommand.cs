using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Assignments.Commands.CreateAssignment;

public record CreateAssignmentCommand(
    int CourseId,
    int TeacherId,
    string Title,
    string? Description,
    DateTime DueDate,
    decimal? MaxMarks
) : IRequest<int>;

public class CreateAssignmentCommandValidator : AbstractValidator<CreateAssignmentCommand>
{
    public CreateAssignmentCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DueDate).GreaterThan(DateTime.UtcNow).WithMessage("موعد التسليم لازم يكون في المستقبل.");
        RuleFor(x => x.MaxMarks).GreaterThan(0).When(x => x.MaxMarks.HasValue);
    }
}

public class CreateAssignmentCommandHandler : IRequestHandler<CreateAssignmentCommand, int>
{
    private readonly IApplicationDbContext _db;

    public CreateAssignmentCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(CreateAssignmentCommand request, CancellationToken cancellationToken)
    {
        var courseOwnedByTeacher = await _db.Courses
            .AnyAsync(c => c.Id == request.CourseId && c.TeacherId == request.TeacherId, cancellationToken);
        if (!courseOwnedByTeacher)
            throw new ForbiddenAccessException();

        var assignment = new Assignment
        {
            CourseId = request.CourseId,
            TeacherId = request.TeacherId,
            Title = request.Title,
            Description = request.Description,
            DueDate = request.DueDate,
            MaxMarks = request.MaxMarks
        };

        _db.Assignments.Add(assignment);
        await _db.SaveChangesAsync(cancellationToken);

        return assignment.Id;
    }
}
