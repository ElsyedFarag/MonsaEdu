using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Common.Interfaces;

// بوابة موحّدة لمنح نقاط التحفيز - أي Handler في أي Feature (إكمال درس، النجاح في امتحان،
// تسليم واجب، تسجيل حضور، إصدار شهادة..) بينادي عليها بدل ما يكرر منطق النقاط/الشارات بنفسه.
// راجع GamificationService (التنفيذ) لتفاصيل منع التكرار وحساب استحقاق الشارات تلقائيًا
public interface IGamificationService
{
    // referenceType/referenceId اختياريين لكن بيُنصح بتمريرهم دايمًا لما يكون فيه كيان واضح
    // مرتبط بالحدث (مثلًا "Lesson"/lessonId) - ده اللي بيمنع منح نفس النقاط مرتين لنفس الحدث
    // بالظبط لو الـ Handler اتنادى أكتر من مرة (إعادة إرسال طلب، إلخ)
    Task AwardPointsAsync(
        int studentId,
        int points,
        PointReason reason,
        string? referenceType = null,
        int? referenceId = null,
        CancellationToken cancellationToken = default);
}
