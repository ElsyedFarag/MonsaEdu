using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Lessons.Commands.DeleteLessonFile;

public record DeleteLessonFileCommand(int FileId, int TeacherId) : IRequest<Unit>;

public class DeleteLessonFileCommandHandler : IRequestHandler<DeleteLessonFileCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public DeleteLessonFileCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(DeleteLessonFileCommand request, CancellationToken cancellationToken)
    {
        var file = await _db.LessonFiles.Include(f => f.Lesson).ThenInclude(l => l.Course)
            .FirstOrDefaultAsync(f => f.Id == request.FileId, cancellationToken)
            ?? throw new NotFoundException(nameof(LessonFile), request.FileId);

        if (file.Lesson.Course.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        _db.LessonFiles.Remove(file);
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
