using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Assignments.Queries.GetStudentSubmission;

// للطالب: يشوف حالة تسليمه لواجب معين (لسه، اتسلم، متأخر، اتصحح)
public record GetStudentSubmissionQuery(int AssignmentId, int StudentId) : IRequest<StudentSubmissionDto?>;

public record StudentSubmissionDto(
    int SubmissionId, DateTime SubmittedAt, SubmissionStatus Status,
    decimal? Marks, string? TeacherFeedback, string? FileUrl, string? AnswerText);

public class GetStudentSubmissionQueryHandler : IRequestHandler<GetStudentSubmissionQuery, StudentSubmissionDto?>
{
    private readonly IApplicationDbContext _db;

    public GetStudentSubmissionQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<StudentSubmissionDto?> Handle(GetStudentSubmissionQuery request, CancellationToken cancellationToken)
    {
        return await _db.AssignmentSubmissions
            .Where(s => s.AssignmentId == request.AssignmentId && s.StudentId == request.StudentId)
            .Select(s => new StudentSubmissionDto(
                s.Id, s.SubmittedAt, s.Status, s.Marks, s.TeacherFeedback, s.FileUrl, s.AnswerText))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
