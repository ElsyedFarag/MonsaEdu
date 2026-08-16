using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Entities;

namespace MonsaEdu.Application.Common.Extensions;

// نقطة تسجيل موحّدة لاستخدام ميزات الذكاء الاصطناعي (بند 3.14) - بتتنادى من كل Handler من
// الأربعة (GenerateExamQuestions، SummarizeLesson، AskStudyAssistant، GenerateStudyPlan) عشان
// نتجنب تكرار نفس 3 الأسطر (Add + SaveChanges) أربع مرات، وتقليل فرصة الغلط في الإملاء لاسم
// الميزة (راجع AiUsageFeatureKeys) في مكان من الأربعة وينسى مكان تاني.
//
// ⚠️ فشل التسجيل نفسه (لو حصل أي مشكلة في قاعدة البيانات وقت الحفظ) ميوقفش استجابة الطلب -
// نتيجة الذكاء الاصطناعي للمستخدم أهم بكتير من دقة إحصائية الاستخدام. لو الحفظ فشل، بيتبلع
// بهدوء (بدون Exception يوصل للمستخدم) - إحصائية استخدام ناقصة سيناريو مقبول جدًا هنا.
public static class AiUsageLoggingExtensions
{
    public static async Task RecordAiUsageAsync(
        this IApplicationDbContext db, string featureKey, int? userId, string userRole, bool wasSuccessful, CancellationToken cancellationToken)
    {
        try
        {
            db.AiUsageLogs.Add(new AiUsageLog
            {
                FeatureKey = featureKey,
                UserId = userId,
                UserRole = userRole,
                WasSuccessful = wasSuccessful,
            });
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // أفضل جهد - راجع الكومنت فوق
        }
    }
}
