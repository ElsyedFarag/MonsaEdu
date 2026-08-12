using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Common.Interfaces;

// طبقة تجريد لخدمة الذكاء الاصطناعي الخاصة بالمحتوى التعليمي - نفس فكرة IEssayGradingAiClient
// بالظبط: مسؤولة عن حاجتين مرتبطين ببعض (توليد أسئلة، وتلخيص محتوى) اللي مصدرهم نص حر و/أو
// ملف PDF واحد مرفق. أي فشل (خدمة معطّلة، Timeout، رفض من الـ API...) بيرجع null دايمًا -
// المدرس/الطالب يرجع للمسار اليدوي العادي (كتابة الأسئلة بنفسه، قراءة الدرس كامل) من غير ما يوقف حاجة
public interface IEducationalContentAiClient
{
    bool IsEnabled { get; }

    Task<GeneratedQuestionsResult?> GenerateQuestionsAsync(GenerateQuestionsAiRequest request, CancellationToken cancellationToken = default);

    Task<LessonSummaryResult?> SummarizeAsync(SummarizeContentAiRequest request, CancellationToken cancellationToken = default);
}

// SourceText: أي نص وصفي متاح عن الدرس (عنوان، وصف قصير كتبه المدرس وقت الطلب...). PdfBase64/PdfFileName
// اختياريين - لو موجودين، بيتبعتوا للنموذج كملف مرفق فعلي (مش استخراج نص يدوي من جانبنا) لأن
// Anthropic Messages API بيقرأ محتوى الـ PDF مباشرة كـ document block، فمحتاجينش أي مكتبة استخراج نص إضافية
public record GenerateQuestionsAiRequest(
    string LessonTitle,
    string CourseTitle,
    string SubjectName,
    string? SourceText,
    string? PdfBase64,
    string? PdfFileName,
    int QuestionCount,
    QuestionType QuestionType,
    DifficultyLevel Difficulty,
    string? ExtraInstructions);

public record GeneratedQuestionsResult(List<GeneratedQuestionSuggestion> Questions);

public record GeneratedQuestionSuggestion(
    string QuestionText,
    QuestionType QuestionType,
    decimal Marks,
    DifficultyLevel Difficulty,
    List<GeneratedChoiceSuggestion> Choices);

public record GeneratedChoiceSuggestion(string ChoiceText, bool IsCorrect);

public record SummarizeContentAiRequest(
    string LessonTitle,
    string CourseTitle,
    string? SourceText,
    string? PdfBase64,
    string? PdfFileName);

public record LessonSummaryResult(string SummaryAr, List<string> KeyPointsAr);
