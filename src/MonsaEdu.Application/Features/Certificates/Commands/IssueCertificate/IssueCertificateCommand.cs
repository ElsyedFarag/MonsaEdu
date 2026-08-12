using MediatR;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Notifications.Commands.SendNotification;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Certificates.Commands.IssueCertificate;

// إصدار شهادة إتمام مادة لطالب - المدرس المالك للمادة بس يقدر يصدرها، ولازم يكون الطالب مشترك (أو كان مشترك) في المادة فعليًا
public record IssueCertificateCommand(int CourseId, int StudentId, int TeacherId, string? CertificateUrl) : IRequest<int>;

public class IssueCertificateCommandValidator : AbstractValidator<IssueCertificateCommand>
{
    public IssueCertificateCommandValidator()
    {
        RuleFor(x => x.CourseId).GreaterThan(0);
        RuleFor(x => x.StudentId).GreaterThan(0);
    }
}

public class IssueCertificateCommandHandler : IRequestHandler<IssueCertificateCommand, int>
{
    // نقاط تحفيز عند إتمام مادة كاملة (أعلى مكافأة نقاط في النظام - إنجاز حقيقي طويل المدى) - راجع GamificationService
    private const int CourseCompletedPoints = 100;

    private readonly IApplicationDbContext _db;
    private readonly ISender _mediator;
    private readonly IGamificationService _gamification;

    public IssueCertificateCommandHandler(IApplicationDbContext db, ISender mediator, IGamificationService gamification)
    {
        _db = db;
        _mediator = mediator;
        _gamification = gamification;
    }

    public async Task<int> Handle(IssueCertificateCommand request, CancellationToken cancellationToken)
    {
        var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == request.CourseId, cancellationToken)
            ?? throw new NotFoundException(nameof(Course), request.CourseId);
        if (course.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        var wasEverSubscribed = await _db.Subscriptions
            .AnyAsync(s => s.StudentId == request.StudentId && s.CourseId == request.CourseId, cancellationToken);
        if (!wasEverSubscribed)
            throw new ConflictException("الطالب ده مش مشترك ولا كان مشترك في هذه المادة من قبل.");

        var alreadyIssued = await _db.Certificates
            .AnyAsync(c => c.StudentId == request.StudentId && c.CourseId == request.CourseId, cancellationToken);
        if (alreadyIssued)
            throw new ConflictException("الشهادة صادرة بالفعل لهذا الطالب في هذه المادة.");

        var certificate = new Certificate
        {
            StudentId = request.StudentId,
            CourseId = request.CourseId,
            IssuedAt = DateTime.UtcNow,
            CertificateUrl = request.CertificateUrl
        };

        _db.Certificates.Add(certificate);
        await _db.SaveChangesAsync(cancellationToken);

        var studentUserId = await _db.Students
            .Where(s => s.Id == request.StudentId)
            .Select(s => s.UserId)
            .FirstAsync(cancellationToken);

        await _mediator.Send(new SendNotificationCommand(
            new List<int> { studentUserId },
            "تهانينا! حصلت على شهادة إتمام",
            $"صدرت لك شهادة إتمام مادة \"{course.Title}\". تقدر تشوفها من صفحة شهاداتي.",
            NotificationChannel.Email), cancellationToken);

        await _gamification.AwardPointsAsync(
            request.StudentId, CourseCompletedPoints, PointReason.CourseCompleted,
            nameof(Certificate), certificate.Id, cancellationToken);

        return certificate.Id;
    }
}
