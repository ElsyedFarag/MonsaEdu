using MediatR;
using FluentValidation;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Courses.Commands.CreateCourse;

public record CreateCourseCommand(
    int TeacherId,
    int SubjectId,
    int GradeId,
    string Title,
    string? Description,
    string? CoverImageUrl,
    decimal Price,
    string? Semester
) : IRequest<int>;

public class CreateCourseCommandValidator : AbstractValidator<CreateCourseCommand>
{
    public CreateCourseCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.SubjectId).GreaterThan(0);
        RuleFor(x => x.GradeId).GreaterThan(0);
    }
}

public class CreateCourseCommandHandler : IRequestHandler<CreateCourseCommand, int>
{
    private readonly IApplicationDbContext _db;

    public CreateCourseCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(CreateCourseCommand request, CancellationToken cancellationToken)
    {
        var teacher = await _db.Teachers.FindAsync(new object[] { request.TeacherId }, cancellationToken)
            ?? throw new Common.Exceptions.NotFoundException(nameof(Teacher), request.TeacherId);

        if (!teacher.IsApproved)
            throw new Common.Exceptions.ForbiddenAccessException();

        var course = new Course
        {
            TeacherId = request.TeacherId,
            SubjectId = request.SubjectId,
            GradeId = request.GradeId,
            Title = request.Title,
            Description = request.Description,
            CoverImageUrl = request.CoverImageUrl,
            Price = request.Price,
            Semester = request.Semester,
            IsPublished = false
        };

        _db.Courses.Add(course);
        await _db.SaveChangesAsync(cancellationToken);

        return course.Id;
    }
}
