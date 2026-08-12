using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Notifications.Commands.SendNotification;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Assignments.Commands.GradeAssignment;

public record GradeAssignmentCommand(int SubmissionId, int TeacherId, decimal Marks, string? TeacherFeedback) : IRequest<Unit>;

public class GradeAssignmentCommandValidator : AbstractValidator<GradeAssignmentCommand>
{
    public GradeAssignmentCommandValidator()
    {
        RuleFor(x => x.Marks).GreaterThanOrEqualTo(0);
    }
}

public class GradeAssignmentCommandHandler : IRequestHandler<GradeAssignmentCommand, Unit>
{
    private readonly IApplicationDbContext _db;
    private readonly ISender _mediator;

    public GradeAssignmentCommandHandler(IApplicationDbContext db, ISender mediator)
    {
        _db = db;
        _mediator = mediator;
    }

    public async Task<Unit> Handle(GradeAssignmentCommand request, CancellationToken cancellationToken)
    {
        var submission = await _db.AssignmentSubmissions
            .Include(s => s.Assignment)
            .Include(s => s.Student).ThenInclude(st => st.User)
            .FirstOrDefaultAsync(s => s.Id == request.SubmissionId, cancellationToken)
            ?? throw new NotFoundException("AssignmentSubmission", request.SubmissionId);

        if (submission.Assignment.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        if (submission.Assignment.MaxMarks.HasValue && request.Marks > submission.Assignment.MaxMarks)
            throw new ConflictException("الدرجة أكبر من الدرجة النهائية للواجب.");

        submission.Marks = request.Marks;
        submission.TeacherFeedback = request.TeacherFeedback;
        submission.Status = SubmissionStatus.Graded;

        await _db.SaveChangesAsync(cancellationToken);

        var maxMarksText = submission.Assignment.MaxMarks.HasValue ? $" من {submission.Assignment.MaxMarks}" : "";
        await _mediator.Send(new SendNotificationCommand(
            new List<int> { submission.Student.User.Id },
            "تم تصحيح واجبك",
            $"واجب \"{submission.Assignment.Title}\" اتصحح، درجتك: {request.Marks}{maxMarksText}",
            NotificationChannel.Email), cancellationToken);

        return Unit.Value;
    }
}
