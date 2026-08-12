namespace MonsaEdu.Application.Common.Models;

// نتيجة مقارنة مشتركة بين تقرير تشابه الواجبات وتقرير تشابه إجابات الامتحان المقالية -
// نفس الشكل في الحالتين فمفيش داعي نكررها في كل Feature لوحدها
public record PlagiarismMatchDto(
    int SubmissionAId, string StudentAName, string ExcerptA,
    int SubmissionBId, string StudentBName, string ExcerptB,
    double SimilarityPercentage, string Severity);
