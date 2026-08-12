using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Courses.Commands.UpdateCourse;

public record UpdateCourseCommand(
    int CourseId, int TeacherId, int SubjectId, int GradeId,
    string Title, string? Description, string? CoverImageUrl, decimal Price, string? Semester) : IRequest<Unit>;

public class UpdateCourseCommandValidator : AbstractValidator<UpdateCourseCommand>
{
    public UpdateCourseCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.SubjectId).GreaterThan(0);
        RuleFor(x => x.GradeId).GreaterThan(0);
    }
}

public class UpdateCourseCommandHandler : IRequestHandler<UpdateCourseCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly IFileStorageService _storage;

    public UpdateCourseCommandHandler(IApplicationDbContext db, IFileStorageService storage)
    {
        _db = db;
        _storage = storage;
    }

    public async Task<Unit> Handle(UpdateCourseCommand request, CancellationToken cancellationToken)
    {
        var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken)
            ?? throw new NotFoundException(nameof(Course), request.CourseId);

        if (course.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        // لو صورة الغلاف اتغيّرت، لازم نحذف القديمة من التخزين - وإلا هتفضل موجودة للأبد
        // بلا أي مرجع ليها في قاعدة البيانات (تراكم تخزين غير محدود بمرور الوقت).
        var oldCoverImageUrl = course.CoverImageUrl;
        var coverImageChanged = oldCoverImageUrl != request.CoverImageUrl;

        course.SubjectId = request.SubjectId;
        course.GradeId = request.GradeId;
        course.Title = request.Title;
        course.Description = request.Description;
        course.CoverImageUrl = request.CoverImageUrl;
        course.Price = request.Price;
        course.Semester = request.Semester;

        await _db.SaveChangesAsync(cancellationToken);

        if (coverImageChanged && !string.IsNullOrWhiteSpace(oldCoverImageUrl))
            await _storage.DeleteAsync(oldCoverImageUrl, cancellationToken);

        return Unit.Value;
    }
}
