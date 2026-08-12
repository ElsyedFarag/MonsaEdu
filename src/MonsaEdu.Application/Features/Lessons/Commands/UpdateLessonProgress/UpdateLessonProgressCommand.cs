using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Lessons.Commands.UpdateLessonProgress;

// بيتنادى بشكل دوري من مشغّل الفيديو بالفرونت اند (كل 10-15 ثانية مثلًا) وقت مشاهدة الطالب للدرس،
// وكمان لما يدوس زرار "تم إكمال الدرس" يدويًا (MarkCompleted=true) - مفيد للدروس اللي من غير فيديو
// (يعني مرفقاتها ملفات بس). آخر نقطة توقف (LastPositionSeconds) بتتسجل في كل الحالات عشان
// خاصية "استكمل من حيث ما وقفت"، حتى لو الدرس اكتمل بالفعل (الطالب يقدر يرجع يراجع أي جزء)
public record UpdateLessonProgressCommand(int LessonId, int StudentId, int PositionSeconds, bool MarkCompleted) : IRequest<Unit>;

public class UpdateLessonProgressCommandValidator : AbstractValidator<UpdateLessonProgressCommand>
{
    public UpdateLessonProgressCommandValidator()
    {
        RuleFor(x => x.PositionSeconds).GreaterThanOrEqualTo(0);
    }
}

public class UpdateLessonProgressCommandHandler : IRequestHandler<UpdateLessonProgressCommand, Unit>
{
    // نقاط تحفيز عند إكمال درس - راجع GamificationService لمنطق منع التكرار وترقية الشارات تلقائيًا
    private const int LessonCompletedPoints = 10;

    private readonly IApplicationDbContext _db;
    private readonly IGamificationService _gamification;

    public UpdateLessonProgressCommandHandler(IApplicationDbContext db, IGamificationService gamification)
    {
        _db = db;
        _gamification = gamification;
    }

    public async Task<Unit> Handle(UpdateLessonProgressCommand request, CancellationToken cancellationToken)
    {
        var lesson = await _db.Lessons.FirstOrDefaultAsync(l => l.Id == request.LessonId, cancellationToken)
            ?? throw new NotFoundException(nameof(Lesson), request.LessonId);

        // نفس شرط الوصول لمشاهدة الدرس (GetLessonForWatchQuery) - الدرس لازم يكون مجاني للمعاينة
        // أو الطالب يكون عنده اشتراك فعّال في المادة، وإلا مفيش داعي نسجّل تقدم لدرس مش مفروض يشوفه أصلًا
        if (!lesson.IsFreePreview)
        {
            var now = DateTime.UtcNow;
            var hasActiveSubscription = await _db.Subscriptions.AnyAsync(s =>
                s.StudentId == request.StudentId &&
                s.CourseId == lesson.CourseId &&
                s.Status == SubscriptionStatus.Active &&
                s.StartDate <= now && s.EndDate >= now, cancellationToken);

            if (!hasActiveSubscription)
                throw new ForbiddenAccessException();
        }

        var progress = await _db.LessonProgresses.FirstOrDefaultAsync(
            p => p.StudentId == request.StudentId && p.LessonId == request.LessonId, cancellationToken);

        if (progress is null)
        {
            progress = new LessonProgress { StudentId = request.StudentId, LessonId = request.LessonId };
            _db.LessonProgresses.Add(progress);
        }

        progress.LastPositionSeconds = request.PositionSeconds;

        // مكتمل لو المستخدم دوس "تم الإكمال" يدويًا، أو لو شاهد 90% أو أكتر من مدة الفيديو.
        // مرة ما بيبقى مكتمل، بيفضل كده حتى لو رجع شاهد جزء أول تاني - مش بنلغي الإكمال أبدًا
        var reachedEnd = lesson.DurationSeconds is > 0 && request.PositionSeconds >= lesson.DurationSeconds * 0.9;
        var justCompleted = false;
        if (!progress.IsCompleted && (request.MarkCompleted || reachedEnd))
        {
            progress.IsCompleted = true;
            progress.CompletedAt = DateTime.UtcNow;
            justCompleted = true;
        }

        await _db.SaveChangesAsync(cancellationToken);

        if (justCompleted)
        {
            await _gamification.AwardPointsAsync(
                request.StudentId, LessonCompletedPoints, PointReason.LessonCompleted,
                nameof(Lesson), lesson.Id, cancellationToken);
        }

        return Unit.Value;
    }
}
