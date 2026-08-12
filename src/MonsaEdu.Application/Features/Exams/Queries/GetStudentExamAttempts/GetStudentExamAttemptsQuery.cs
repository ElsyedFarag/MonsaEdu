using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Features.Exams.Queries.GetStudentExamAttempts;

public record GetStudentExamAttemptsQuery(int StudentId) : IRequest<List<StudentExamAttemptDto>>;

public record StudentExamAttemptDto(int AttemptId, int ExamId, string ExamTitle, decimal? TotalScore, string Status, DateTime StartedAt);

public class GetStudentExamAttemptsQueryHandler : IRequestHandler<GetStudentExamAttemptsQuery, List<StudentExamAttemptDto>>
{
    private readonly IApplicationDbContext _db;

    public GetStudentExamAttemptsQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<StudentExamAttemptDto>> Handle(GetStudentExamAttemptsQuery request, CancellationToken cancellationToken)
    {
        return await _db.ExamAttempts
            .Include(a => a.Exam)
            .Where(a => a.StudentId == request.StudentId)
            .OrderByDescending(a => a.StartedAt)
            .Select(a => new StudentExamAttemptDto(a.Id, a.ExamId, a.Exam.Title, a.TotalScore, a.Status.ToString(), a.StartedAt))
            .ToListAsync(cancellationToken);
    }
}
