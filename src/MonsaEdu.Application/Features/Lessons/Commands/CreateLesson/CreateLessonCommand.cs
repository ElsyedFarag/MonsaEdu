using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Lessons.Commands.CreateLesson;

public record CreateLessonCommand(
    int CourseId,
    int TeacherId,
    string Title,
    string? VideoUrl,
    int? DurationSeconds,
    int OrderIndex,
    bool IsFreePreview
) : IRequest<int>;

public class CreateLessonCommandValidator : AbstractValidator<CreateLessonCommand>
{
    public CreateLessonCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.OrderIndex).GreaterThanOrEqualTo(0);
    }
}

public class CreateLessonCommandHandler : IRequestHandler<CreateLessonCommand, int>
{
    private readonly IApplicationDbContext _db;
    private readonly IBackgroundJobScheduler _jobScheduler;

    public CreateLessonCommandHandler(IApplicationDbContext db, IBackgroundJobScheduler jobScheduler)
    {
        _db = db;
        _jobScheduler = jobScheduler;
    }

    public async Task<int> Handle(CreateLessonCommand request, CancellationToken cancellationToken)
    {
        var courseOwnedByTeacher = await _db.Courses
            .AnyAsync(c => c.Id == request.CourseId && c.TeacherId == request.TeacherId, cancellationToken);
        if (!courseOwnedByTeacher)
            throw new ForbiddenAccessException();

        var lesson = new Lesson
        {
            CourseId = request.CourseId,
            Title = request.Title,
            VideoUrl = request.VideoUrl,
            DurationSeconds = request.DurationSeconds,
            OrderIndex = request.OrderIndex,
            IsFreePreview = request.IsFreePreview
        };

        _db.Lessons.Add(lesson);
        await _db.SaveChangesAsync(cancellationToken);

        // تحويل الفيديو لصيغة HLS تكيفية في الخلفية (بند 4 - البث التكيفي) - مش بيعطّل استجابة
        // الطلب الحالي، والفيديو الخام شغال عادي (Progressive Download) لحد ما التحويل يخلص
        if (!string.IsNullOrWhiteSpace(request.VideoUrl))
            _jobScheduler.EnqueueLessonVideoTranscoding(lesson.Id);

        return lesson.Id;
    }
}
