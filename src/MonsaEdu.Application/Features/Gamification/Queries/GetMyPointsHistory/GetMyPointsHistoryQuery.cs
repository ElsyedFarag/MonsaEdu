using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Gamification.Queries.GetMyPointsHistory;

// سجل نقاط الطالب بشكل تاريخي (Pagination) - مفيد لشاشة "سجل نقاطي" عشان يفهم منين جاله كل نقطة
public record GetMyPointsHistoryQuery(int StudentId, int Page = 1, int PageSize = 20) : IRequest<PointsHistoryDto>;

public record PointsHistoryItemDto(int Points, PointReason Reason, string ReasonLabelAr, DateTime CreatedAt);

public record PointsHistoryDto(int TotalCount, List<PointsHistoryItemDto> Items);

public class GetMyPointsHistoryQueryHandler : IRequestHandler<GetMyPointsHistoryQuery, PointsHistoryDto>
{
    private readonly IApplicationDbContext _db;

    public GetMyPointsHistoryQueryHandler(IApplicationDbContext db) => _db = db;

    public async Task<PointsHistoryDto> Handle(GetMyPointsHistoryQuery request, CancellationToken cancellationToken)
    {
        var query = _db.PointTransactions.Where(p => p.StudentId == request.StudentId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(p => new { p.Points, p.Reason, p.CreatedAt })
            .ToListAsync(cancellationToken);

        var mapped = items
            .Select(p => new PointsHistoryItemDto(p.Points, p.Reason, ReasonLabel(p.Reason), p.CreatedAt))
            .ToList();

        return new PointsHistoryDto(totalCount, mapped);
    }

    private static string ReasonLabel(PointReason reason) => reason switch
    {
        PointReason.LessonCompleted => "إكمال درس",
        PointReason.ExamPassed => "النجاح في امتحان",
        PointReason.PerfectExamScore => "الدرجة النهائية في امتحان",
        PointReason.AssignmentSubmittedOnTime => "تسليم واجب في الميعاد",
        PointReason.AttendancePresent => "حضور بث مباشر",
        PointReason.CourseCompleted => "إتمام مادة",
        _ => reason.ToString()
    };
}
