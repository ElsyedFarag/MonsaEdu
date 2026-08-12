using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Assignments.Commands.SubmitAssignment;

// تسليم الواجب من الطالب - بيدعم إعادة التسليم قبل ما المدرس يصححه
public record SubmitAssignmentCommand(
    int AssignmentId,
    int StudentId,
    string? FileUrl,
    string? AnswerText
) : IRequest<int>;

public class SubmitAssignmentCommandValidator : AbstractValidator<SubmitAssignmentCommand>
{
    public SubmitAssignmentCommandValidator()
    {
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.FileUrl) || !string.IsNullOrWhiteSpace(x.AnswerText))
            .WithMessage("لازم ترفع ملف أو تكتب إجابة نصية.");
    }
}

public class SubmitAssignmentCommandHandler : IRequestHandler<SubmitAssignmentCommand, int>
{
    // نقاط تحفيز عند تسليم واجب في الميعاد (مش متأخر) - راجع GamificationService
    private const int OnTimeSubmissionPoints = 15;

    private readonly IApplicationDbContext _db;
    private readonly IGamificationService _gamification;

    public SubmitAssignmentCommandHandler(IApplicationDbContext db, IGamificationService gamification)
    {
        _db = db;
        _gamification = gamification;
    }

    public async Task<int> Handle(SubmitAssignmentCommand request, CancellationToken cancellationToken)
    {
        var assignment = await _db.Assignments.FindAsync(new object[] { request.AssignmentId }, cancellationToken)
            ?? throw new NotFoundException(nameof(Assignment), request.AssignmentId);

        var now = DateTime.UtcNow;
        var hasActiveSubscription = await _db.Subscriptions.AnyAsync(s =>
            s.StudentId == request.StudentId &&
            s.CourseId == assignment.CourseId &&
            s.Status == SubscriptionStatus.Active &&
            s.StartDate <= now && s.EndDate >= now, cancellationToken);
        if (!hasActiveSubscription)
            throw new ForbiddenAccessException();

        var existing = await _db.AssignmentSubmissions.FirstOrDefaultAsync(
            s => s.AssignmentId == request.AssignmentId && s.StudentId == request.StudentId, cancellationToken);

        if (existing is not null)
        {
            if (existing.Status == SubmissionStatus.Graded)
                throw new ConflictException("تم تصحيح الواجب بالفعل ولا يمكن إعادة التسليم.");

            existing.FileUrl = request.FileUrl;
            existing.AnswerText = request.AnswerText;
            existing.SubmittedAt = DateTime.UtcNow;
            existing.Status = DateTime.UtcNow > assignment.DueDate ? SubmissionStatus.Late : SubmissionStatus.Submitted;

            await _db.SaveChangesAsync(cancellationToken);

            if (existing.Status == SubmissionStatus.Submitted)
            {
                await _gamification.AwardPointsAsync(
                    request.StudentId, OnTimeSubmissionPoints, PointReason.AssignmentSubmittedOnTime,
                    nameof(AssignmentSubmission), existing.Id, cancellationToken);
            }

            return existing.Id;
        }

        var submission = new AssignmentSubmission
        {
            AssignmentId = request.AssignmentId,
            StudentId = request.StudentId,
            FileUrl = request.FileUrl,
            AnswerText = request.AnswerText,
            SubmittedAt = DateTime.UtcNow,
            Status = DateTime.UtcNow > assignment.DueDate ? SubmissionStatus.Late : SubmissionStatus.Submitted
        };

        _db.AssignmentSubmissions.Add(submission);
        await _db.SaveChangesAsync(cancellationToken);

        if (submission.Status == SubmissionStatus.Submitted)
        {
            await _gamification.AwardPointsAsync(
                request.StudentId, OnTimeSubmissionPoints, PointReason.AssignmentSubmittedOnTime,
                nameof(AssignmentSubmission), submission.Id, cancellationToken);
        }

        return submission.Id;
    }
}
