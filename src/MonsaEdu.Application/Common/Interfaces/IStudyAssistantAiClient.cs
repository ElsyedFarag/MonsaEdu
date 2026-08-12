namespace MonsaEdu.Application.Common.Interfaces;

// طبقة تجريد لمساعد الطالب الدراسي بالذكاء الاصطناعي - ميزتان:
// 1) محادثة تفاعلية (Chat) لأسئلة الطالب الدراسية العامة
// 2) اقتراح خطة مذاكرة مبنية على أداء الطالب الفعلي (درجات + حضور) من قاعدة البيانات
//
// ⚠️ مفيش أي تخزين للمحادثة في قاعدة البيانات هنا بقصد (نفس فلسفة IEssayGradingAiClient:
// مفيش "حقيقة" بتتثبّت من غير مراجعة). الفرونت إند هو اللي بيحتفظ بسجل المحادثة الحالية في الذاكرة
// ويبعته كامل مع كل رسالة جديدة (نفس فكرة "لا ذاكرة بين الاستدعاءات" في أي تكامل Messages API عادي) -
// ده قرار تصميم مقصود يبسّط الميزة ويتجنب أي تعقيد تخزين/خصوصية إضافي لمحادثات الطلاب
public interface IStudyAssistantAiClient
{
    bool IsEnabled { get; }

    Task<string?> AskAsync(StudyAssistantChatRequest request, CancellationToken cancellationToken = default);

    Task<StudyPlanSuggestion?> SuggestStudyPlanAsync(StudentPerformanceSnapshot snapshot, CancellationToken cancellationToken = default);
}

public record StudyAssistantChatTurn(string Role, string Content); // Role: "user" أو "assistant"

// CourseContext اختياري: لو الطالب فاتح المساعد من داخل مادة معينة، بنمرر اسمها/مادتها عشان
// الإجابات تبقى أقرب لسياقه، لكن المساعد لسه بيقدر يجاوب أسئلة دراسية عامة من غيرها
public record StudyAssistantChatRequest(
    List<StudyAssistantChatTurn> History,
    string Message,
    string? CourseContext);

public record WeakSubjectSnapshot(string SubjectName, decimal AveragePercent, int ItemsCount);

public record StudentPerformanceSnapshot(
    decimal? OverallAveragePercent,
    decimal? TrendPercent,
    int TotalGradedItems,
    List<WeakSubjectSnapshot> WeakSubjects,
    double? AttendanceRatePercent,
    int TotalAttendanceRecords);

public record StudyPlanSuggestion(string OverviewAr, List<string> FocusAreasAr, List<string> WeeklyActionsAr);
