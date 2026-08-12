using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Lessons.Commands.AddLessonFile;

public record AddLessonFileCommand(
    int LessonId, int TeacherId, string FileUrl, string? FileName, string? FileType
) : IRequest<int>;

public class AddLessonFileCommandValidator : AbstractValidator<AddLessonFileCommand>
{
    public AddLessonFileCommandValidator()
    {
        RuleFor(x => x.FileUrl).NotEmpty().MaximumLength(2048);
    }
}

public class AddLessonFileCommandHandler : IRequestHandler<AddLessonFileCommand, int>
{
    private readonly IApplicationDbContext _db;

    public AddLessonFileCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(AddLessonFileCommand request, CancellationToken cancellationToken)
    {
        var lesson = await _db.Lessons.Include(l => l.Course)
            .FirstOrDefaultAsync(l => l.Id == request.LessonId, cancellationToken)
            ?? throw new NotFoundException(nameof(Lesson), request.LessonId);

        if (lesson.Course.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        var file = new LessonFile
        {
            LessonId = request.LessonId,
            FileUrl = request.FileUrl,
            FileName = request.FileName,
            FileType = request.FileType
        };

        _db.LessonFiles.Add(file);
        await _db.SaveChangesAsync(cancellationToken);

        return file.Id;
    }
}
