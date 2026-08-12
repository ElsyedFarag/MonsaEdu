using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Features.Lessons.Queries.GetLessonForEdit;

// بيرجّع بيانات الدرس كاملة (بما فيها رابط الفيديو) للمدرس المالك بس، عشان يقدر يعدّل الدرس
// من غير ما نسرّب رابط الفيديو من الـ Endpoint العام اللي بيشوفه أي زائر
public record GetLessonForEditQuery(int LessonId, int TeacherId) : IRequest<LessonEditDto>;

public record LessonEditDto(int Id, string Title, string? VideoUrl, int? DurationSeconds, int OrderIndex, bool IsFreePreview, List<LessonFileDto> Files);

public record LessonFileDto(int Id, string FileUrl, string? FileName, string? FileType);

public class GetLessonForEditQueryHandler : IRequestHandler<GetLessonForEditQuery, LessonEditDto>
{
    private readonly IApplicationDbContext _db;

    public GetLessonForEditQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<LessonEditDto> Handle(GetLessonForEditQuery request, CancellationToken cancellationToken)
    {
        var lesson = await _db.Lessons.Include(l => l.Course).Include(l => l.Files)
            .FirstOrDefaultAsync(l => l.Id == request.LessonId, cancellationToken)
            ?? throw new NotFoundException(nameof(Lesson), request.LessonId);

        if (lesson.Course.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        return new LessonEditDto(
            lesson.Id, lesson.Title, lesson.VideoUrl, lesson.DurationSeconds, lesson.OrderIndex, lesson.IsFreePreview,
            lesson.Files.Select(f => new LessonFileDto(f.Id, f.FileUrl, f.FileName, f.FileType)).ToList());
    }
}
