using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Extensions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Admin.Queries.GetPlatformSettings;
using MonsaEdu.Domain.Constants;
using MonsaEdu.Domain.Entities;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Lessons.Commands.SummarizeLesson;

// تلخيص محتوى درس بالذكاء الاصطناعي (بند 3.14 في وثيقة المتطلبات) - متاح لنفس اللي عنده صلاحية
// مشاهدة الدرس أصلًا (نفس فحص الوصول بالظبط اللي في GetLessonForWatchQuery): طالب مشترك فعليًا
// أو الدرس معاينة مجانية، أو المدرّس المالك، أو الإدارة. النتيجة مش بتتخزّن - بتتحسب وقت الطلب بس
public record SummarizeLessonCommand(int LessonId, int? StudentId, int? TeacherId, bool IsPrivilegedStaff) : IRequest<SummarizeLessonResult>;

public record SummarizeLessonResult(bool IsAvailable, string? SummaryAr, List<string> KeyPointsAr);

public class SummarizeLessonCommandHandler : IRequestHandler<SummarizeLessonCommand, SummarizeLessonResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IEducationalContentAiClient _aiClient;
    private readonly IRemoteFileDownloader _downloader;
    private readonly ISender _mediator;

    public SummarizeLessonCommandHandler(
        IApplicationDbContext db, IEducationalContentAiClient aiClient, IRemoteFileDownloader downloader, ISender mediator)
    {
        _db = db;
        _aiClient = aiClient;
        _downloader = downloader;
        _mediator = mediator;
    }

    public async Task<SummarizeLessonResult> Handle(SummarizeLessonCommand request, CancellationToken cancellationToken)
    {
        var lesson = await _db.Lessons
            .Include(l => l.Course)
            .Include(l => l.Files)
            .FirstOrDefaultAsync(l => l.Id == request.LessonId, cancellationToken)
            ?? throw new NotFoundException(nameof(Lesson), request.LessonId);

        // نفس منطق فحص الوصول بالظبط في GetLessonForWatchQueryHandler - راجعه لو احتجت تعديل الاتنين مع بعض
        var isOwningTeacher = request.TeacherId is not null && lesson.Course.TeacherId == request.TeacherId;
        if (!request.IsPrivilegedStaff && !isOwningTeacher && !lesson.IsFreePreview)
        {
            var now = DateTime.UtcNow;
            var hasActiveSubscription = request.StudentId is not null && await _db.Subscriptions.AnyAsync(s =>
                s.StudentId == request.StudentId &&
                s.CourseId == lesson.CourseId &&
                s.Status == SubscriptionStatus.Active &&
                s.StartDate <= now && s.EndDate >= now, cancellationToken);

            if (!hasActiveSubscription)
                throw new ForbiddenAccessException();
        }

        // مين اللي بيسأل - محتاجينه لتسجيل الاستخدام (راجع RecordAiUsageAsync) بغض النظر عن نتيجة
        // الطلب. لو إدارة (مش طالب ولا مدرس)، بنسجّل بدون معرّف مستخدم مرتبط (نادر جدًا عمليًا)
        var (usageUserId, usageUserRole) = request.StudentId is not null
            ? (request.StudentId, "Student")
            : request.TeacherId is not null
                ? (request.TeacherId, "Teacher")
                : ((int?)null, "Staff");

        if (!_aiClient.IsEnabled)
        {
            await _db.RecordAiUsageAsync(AiUsageFeatureKeys.SummarizeLesson, usageUserId, usageUserRole, wasSuccessful: false, cancellationToken);
            return new SummarizeLessonResult(false, null, new List<string>());
        }

        var platformSettings = await _mediator.Send(new GetPlatformSettingsQuery(), cancellationToken);
        if (!platformSettings.EducationalContentAiEnabled)
        {
            await _db.RecordAiUsageAsync(AiUsageFeatureKeys.SummarizeLesson, usageUserId, usageUserRole, wasSuccessful: false, cancellationToken);
            return new SummarizeLessonResult(false, null, new List<string>());
        }

        var pdfFile = lesson.Files.FirstOrDefault(f =>
            (f.FileType?.Contains("pdf", StringComparison.OrdinalIgnoreCase) ?? false) ||
            f.FileUrl.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase));

        string? pdfBase64 = null;
        if (pdfFile is not null)
        {
            var downloaded = await _downloader.DownloadAsync(pdfFile.FileUrl, cancellationToken);
            if (downloaded is not null)
                pdfBase64 = Convert.ToBase64String(downloaded.Bytes);
        }

        var aiRequest = new SummarizeContentAiRequest(lesson.Title, lesson.Course.Title, SourceText: null, pdfBase64, pdfFile?.FileName);
        var result = await _aiClient.SummarizeAsync(aiRequest, cancellationToken);

        await _db.RecordAiUsageAsync(AiUsageFeatureKeys.SummarizeLesson, usageUserId, usageUserRole, wasSuccessful: result is not null, cancellationToken);

        return result is null
            ? new SummarizeLessonResult(false, null, new List<string>())
            : new SummarizeLessonResult(true, result.SummaryAr, result.KeyPointsAr);
    }
}
