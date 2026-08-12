using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Lessons.Commands.DeleteLesson;

public record DeleteLessonCommand(int LessonId, int TeacherId) : IRequest<Unit>;

public class DeleteLessonCommandHandler : IRequestHandler<DeleteLessonCommand, Unit>
{
    private readonly IApplicationDbContext _db;

    public DeleteLessonCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<Unit> Handle(DeleteLessonCommand request, CancellationToken cancellationToken)
    {
        var lesson = await _db.Lessons.Include(l => l.Course)
            .FirstOrDefaultAsync(l => l.Id == request.LessonId, cancellationToken)
            ?? throw new NotFoundException(nameof(Lesson), request.LessonId);

        if (lesson.Course.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        _db.Lessons.Remove(lesson);
        await _db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
