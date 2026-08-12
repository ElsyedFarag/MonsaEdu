using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Exams.Commands.RecordExamViolation;

// الفرونت اند بيبعت النداء ده كل مرة يرصد فيها إن الطالب سايب تبويب/نافذة الامتحان (Page
// Visibility API) وقت ما المحاولة لسه شغالة. ده مؤشر لكشف غش محتمل مش دليل قاطع (ممكن يكون
// اتصال ضعيف أو تنبيه هاتف عادي)، فبتفضل المحاولة شغالة عادي وبيتسجّل بس العدّاد ليشوفه
// المدرس وقت التصحيح ويقرر بنفسه - مفيش أي إجراء تلقائي (زي إلغاء المحاولة) هنا عمدًا
public record RecordExamViolationCommand(int AttemptId, int StudentId) : IRequest<int>;

public class RecordExamViolationCommandHandler : IRequestHandler<RecordExamViolationCommand, int>
{
    private readonly IApplicationDbContext _db;

    public RecordExamViolationCommandHandler(IApplicationDbContext db) => _db = db;

    public async Task<int> Handle(RecordExamViolationCommand request, CancellationToken cancellationToken)
    {
        var attempt = await _db.ExamAttempts.FirstOrDefaultAsync(a => a.Id == request.AttemptId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.ExamAttempt), request.AttemptId);

        if (attempt.StudentId != request.StudentId)
            throw new ForbiddenAccessException();

        // لو المحاولة خلصت بالفعل، ملهاش معنى نسجّل مخالفة جديدة عليها (ممكن حدث الرصد يوصل
        // متأخر شوية بعد التسليم لظروف الشبكة) - بنرجّع العدد الحالي زي ما هو من غير زيادة
        if (attempt.Status == ExamAttemptStatus.InProgress)
            attempt.TabSwitchCount += 1;

        await _db.SaveChangesAsync(cancellationToken);
        return attempt.TabSwitchCount;
    }
}
