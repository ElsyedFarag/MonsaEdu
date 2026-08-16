using MediatR;
using Microsoft.EntityFrameworkCore;
using FluentValidation;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Extensions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Admin.Queries.GetPlatformSettings;
using MonsaEdu.Domain.Constants;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Exams.Commands.GenerateExamQuestions;

// توليد أسئلة اختبار تلقائيًا بالذكاء الاصطناعي من محتوى درس معيّن (بند 3.14 في وثيقة المتطلبات) -
// النتيجة اقتراحات بس، مبتتخزّنش في بنك الأسئلة تلقائيًا. المدرس بيراجعها/يعدّلها في الفرونت إند،
// وبعدين يحفظ اللي عاجبه فعليًا عن طريق SaveGeneratedQuestionsCommand. لو فيه ملف PDF مرفق بالدرس،
// بيتحمّل ويتبعت للنموذج كملف فعلي (راجع الشرح في AnthropicEducationalContentAiClient)
public record GenerateExamQuestionsCommand(
    int LessonId,
    int TeacherId,
    int QuestionCount,
    QuestionType QuestionType,
    DifficultyLevel Difficulty,
    string? ExtraInstructions
) : IRequest<GenerateExamQuestionsResult>;

public record GenerateExamQuestionsResult(bool IsAvailable, int SubjectId, List<GeneratedQuestionDto> Questions);

public record GeneratedQuestionDto(string QuestionText, QuestionType QuestionType, decimal Marks, DifficultyLevel Difficulty, List<GeneratedChoiceDto> Choices);

public record GeneratedChoiceDto(string ChoiceText, bool IsCorrect);

public class GenerateExamQuestionsCommandValidator : AbstractValidator<GenerateExamQuestionsCommand>
{
    public GenerateExamQuestionsCommandValidator()
    {
        RuleFor(x => x.QuestionCount).InclusiveBetween(1, 20);
    }
}

public class GenerateExamQuestionsCommandHandler : IRequestHandler<GenerateExamQuestionsCommand, GenerateExamQuestionsResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IEducationalContentAiClient _aiClient;
    private readonly IRemoteFileDownloader _downloader;
    private readonly ISender _mediator;

    public GenerateExamQuestionsCommandHandler(
        IApplicationDbContext db, IEducationalContentAiClient aiClient, IRemoteFileDownloader downloader, ISender mediator)
    {
        _db = db;
        _aiClient = aiClient;
        _downloader = downloader;
        _mediator = mediator;
    }

    public async Task<GenerateExamQuestionsResult> Handle(GenerateExamQuestionsCommand request, CancellationToken cancellationToken)
    {
        var lesson = await _db.Lessons
            .Include(l => l.Course).ThenInclude(c => c.Subject)
            .Include(l => l.Files)
            .FirstOrDefaultAsync(l => l.Id == request.LessonId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.Lesson), request.LessonId);

        if (lesson.Course.TeacherId != request.TeacherId)
            throw new ForbiddenAccessException();

        var subjectId = lesson.Course.SubjectId;

        // مفعّلة تقنيًا (مفتاح API موجود) وكمان مفعّلة من لوحة تحكم الأدمن - الاتنين لازم يكونوا
        // "شغّالين" مع بعض (راجع الشرح في PlatformSettingKeys.EducationalContentAiEnabled)
        var platformSettings = await _mediator.Send(new GetPlatformSettingsQuery(), cancellationToken);
        if (!platformSettings.EducationalContentAiEnabled || !_aiClient.IsEnabled)
        {
            await _db.RecordAiUsageAsync(AiUsageFeatureKeys.GenerateExamQuestions, request.TeacherId, "Teacher", wasSuccessful: false, cancellationToken);
            return new GenerateExamQuestionsResult(false, subjectId, new List<GeneratedQuestionDto>());
        }

        // أول ملف مرفق يبدو إنه PDF (بحسب النوع أو امتداد الرابط) - راجع التعليق في
        // IRemoteFileDownloader عن سبب استخدام الملف الخام بدل استخراج نص يدوي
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

        // ملحوظة: كيان الدرس (Lesson) مالوش حقل "وصف/محتوى نصي" منفصل عن العنوان في السكيما الحالية -
        // فمصدر النص الوحيد المتاح هو العنوان + أي تعليمات إضافية كتبها المدرس وقت الطلب + ملف الـ PDF
        // المرفق (لو موجود). ده كافي غالبًا لأن الـ PDF هو المصدر الأساسي المتوقع في الاستخدام الحقيقي
        var aiRequest = new GenerateQuestionsAiRequest(
            lesson.Title, lesson.Course.Title, lesson.Course.Subject.Name,
            SourceText: null,
            PdfBase64: pdfBase64, PdfFileName: pdfFile?.FileName,
            QuestionCount: request.QuestionCount, QuestionType: request.QuestionType, Difficulty: request.Difficulty,
            ExtraInstructions: request.ExtraInstructions);

        var result = await _aiClient.GenerateQuestionsAsync(aiRequest, cancellationToken);
        if (result is null)
        {
            await _db.RecordAiUsageAsync(AiUsageFeatureKeys.GenerateExamQuestions, request.TeacherId, "Teacher", wasSuccessful: false, cancellationToken);
            return new GenerateExamQuestionsResult(false, subjectId, new List<GeneratedQuestionDto>());
        }

        var questions = result.Questions
            .Select(q => new GeneratedQuestionDto(
                q.QuestionText, q.QuestionType, q.Marks, q.Difficulty,
                q.Choices.Select(c => new GeneratedChoiceDto(c.ChoiceText, c.IsCorrect)).ToList()))
            .ToList();

        await _db.RecordAiUsageAsync(AiUsageFeatureKeys.GenerateExamQuestions, request.TeacherId, "Teacher", wasSuccessful: true, cancellationToken);
        return new GenerateExamQuestionsResult(true, subjectId, questions);
    }
}
