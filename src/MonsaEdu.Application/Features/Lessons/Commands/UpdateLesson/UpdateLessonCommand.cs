using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Lessons.Commands.UpdateLesson;

public record UpdateLessonCommand(
    int LessonId, int TeacherId, string Title, string? VideoUrl,
    int? DurationSeconds, int OrderIndex, bool IsFreePreview) : IRequest<Unit>;

public class UpdateLessonCommandValidator : AbstractValidator<UpdateLessonCommand>
{
    public UpdateLessonCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.OrderIndex).GreaterThanOrEqualTo(0);
    }
}

public class UpdateLessonCommandHandler : IRequestHandler<UpdateLessonCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly IBackgroundJobScheduler _jobScheduler;

    public UpdateLessonCommandHandler(IApplicationDbContext db, IBackgroundJobScheduler jobScheduler)
    {
        _db = db;
        _jobScheduler = jobScheduler;
    }

    public async Task<Unit> Handle(UpdateLessonCommand request, CancellationToken cancellationToken)
    {
        var lesson = await _db.Lessons.Include(l => l.Course)
            .FirstOrDefaultAsync(l => l.Id == request.LessonId, cancellationToken)
            ?? throw new NotFoundException(nameof(Lesson), request.LessonId);

        if (lesson.Course.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        var videoUrlChanged = lesson.VideoUrl != request.VideoUrl;

        lesson.Title = request.Title;
        lesson.VideoUrl = request.VideoUrl;
        lesson.DurationSeconds = request.DurationSeconds;
        lesson.OrderIndex = request.OrderIndex;
        lesson.IsFreePreview = request.IsFreePreview;

        await _db.SaveChangesAsync(cancellationToken);

        // نجدول تحويل جديد بس لو الفيديو اتغيّر فعلًا - مش كل مرة المدرس يحفظ تعديل بسيط
        // (زي تغيير العنوان) من غير ما يلمس الفيديو، وإلا هنعيد تحويل نفس الفيديو من غير داعي
        if (videoUrlChanged && !string.IsNullOrWhiteSpace(request.VideoUrl))
            _jobScheduler.EnqueueLessonVideoTranscoding(lesson.Id);

        return Unit.Value;
    }
}
