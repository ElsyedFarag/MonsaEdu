using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Exams.Queries.GetExamAttemptsForGrading;

// للمدرس: محاولات امتحان معين لسه محتاجة تصحيح يدوي (فيها سؤال مقالي/ترتيب/رفع صورة معلّق)
public record GetExamAttemptsForGradingQuery(int ExamId, int TeacherId) : IRequest<List<AttemptForGradingDto>>;

public record AttemptForGradingDto(int AttemptId, string StudentName, DateTime SubmittedAt, int PendingAnswersCount, int TabSwitchCount);

public class GetExamAttemptsForGradingQueryHandler : IRequestHandler<GetExamAttemptsForGradingQuery, List<AttemptForGradingDto>>
{
    private readonly IApplicationDbContext _db;

    public GetExamAttemptsForGradingQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<List<AttemptForGradingDto>> Handle(GetExamAttemptsForGradingQuery request, CancellationToken cancellationToken)
    {
        var ownsExam = await _db.Exams.AnyAsync(e => e.Id == request.ExamId && e.TeacherId == request.TeacherId, cancellationToken);
        if (!ownsExam)
            throw new ForbiddenAccessException();

        return await _db.ExamAttempts
            .Include(a => a.Student).ThenInclude(s => s.User)
            .Include(a => a.Answers)
            .Where(a => a.ExamId == request.ExamId && a.Status == ExamAttemptStatus.Submitted)
            .Select(a => new AttemptForGradingDto(
                a.Id, a.Student.User.FullName, a.SubmittedAt!.Value,
                a.Answers.Count(ans => ans.ObtainedMarks == null), a.TabSwitchCount))
            .ToListAsync(cancellationToken);
    }
}
