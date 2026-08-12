using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Exams.Queries.GetCourseExams;

// قائمة امتحانات مادة معينة - مطلوبة للطالب عشان يشوف الامتحانات المتاحة قبل ما يبدأ فيها
public record GetCourseExamsQuery(int CourseId, int? StudentId = null) : IRequest<List<CourseExamDto>>;

public record CourseExamDto(
    int ExamId, string Title, int DurationMinutes, decimal? TotalMarks, DateTime? StartDate, DateTime? EndDate,
    int? MyAttemptId, string? MyAttemptStatus, decimal? MyScore);

public class GetCourseExamsQueryHandler : IRequestHandler<GetCourseExamsQuery, List<CourseExamDto>>
{
    private readonly IApplicationDbContext _db;

    public GetCourseExamsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<CourseExamDto>> Handle(GetCourseExamsQuery request, CancellationToken cancellationToken)
    {
        var exams = await _db.Exams
            .Where(e => e.CourseId == request.CourseId)
            .OrderByDescending(e => e.StartDate)
            .ToListAsync(cancellationToken);

        var examIds = exams.Select(e => e.Id).ToList();

        var myAttempts = request.StudentId.HasValue
            ? await _db.ExamAttempts
                .Where(a => examIds.Contains(a.ExamId) && a.StudentId == request.StudentId)
                .ToListAsync(cancellationToken)
            : new List<Domain.Entities.ExamAttempt>();

        return exams.Select(e =>
        {
            var attempt = myAttempts.FirstOrDefault(a => a.ExamId == e.Id);
            return new CourseExamDto(
                e.Id, e.Title, e.DurationMinutes, e.TotalMarks, e.StartDate, e.EndDate,
                attempt?.Id, attempt?.Status.ToString(), attempt?.TotalScore);
        }).ToList();
    }
}
