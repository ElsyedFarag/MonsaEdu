namespace MonsaEdu.Domain.Common;

public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

// حذف ناعم اختياري: الكيانات "المحتوى" (زي المادة، الدرس، التقييم...) اللي منطقي نحتفظ بنسخة
// منها بعد الحذف (تعافي من غلطة، تدقيق) بتنفّذ الواجهة دي. أي كيان بينفّذها، حذفه
// (_db.Xxx.Remove(entity)) بيتحوّل تلقائيًا لتحديث IsDeleted=true بدل حذف فعلي (راجع
// ApplicationDbContext.SaveChangesAsync)، وبيتفلتر تلقائيًا من كل استعلام عادي.
// عمدًا مش كل BaseEntity بينفّذها - كيانات زي RefreshToken/OtpCode لازم تتحذف فعليًا وتفضل
// صغيرة (راجع CleanupExpiredDataJob)، والحذف الناعم فيها هيبطّل الغرض من التنظيف الدوري خالص
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }
    DateTime? DeletedAt { get; set; }
}
