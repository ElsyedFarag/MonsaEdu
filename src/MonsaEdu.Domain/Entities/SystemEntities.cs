using MonsaEdu.Domain.Common;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Domain.Entities;

public class SystemSetting : BaseEntity
{
    public string Key { get; set; } = null!;
    public string? Value { get; set; }
    public string? Description { get; set; }
}

// إعدادات إدارية لكل وسيلة دفع (تفعيل/تعطيل + تعليمات تظهر للطالب وقت الدفع، زي رقم المحفظة أو رقم الحساب البنكي)
public class PaymentMethodSetting : BaseEntity
{
    public PaymentMethod Method { get; set; }
    public bool IsEnabled { get; set; } = true;
    public string? DisplayNameAr { get; set; }
    public string? Instructions { get; set; }
}

// بانرات/إعلانات إدارية بتتعرض في الصفحة الرئيسية
public class Advertisement : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public string Title { get; set; } = null!;
    public string? ImageUrl { get; set; }
    public string? LinkUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}

public class AuditLog : BaseEntity
{
    public int? UserId { get; set; }
    public User? User { get; set; }
    public string Action { get; set; } = null!;
    public string? EntityName { get; set; }
    public int? EntityId { get; set; }
    public string? OldValue { get; set; } // JSON
    public string? NewValue { get; set; } // JSON
    public string? IpAddress { get; set; }
}

// سجل استخدام ميزات الذكاء الاصطناعي المتقدمة (بند 3.14 في وثيقة المتطلبات) - سجل تحليلي/تكلفة
// (Usage Metering) مستقل عمدًا عن AuditLog فوق: AuditLog سجل أمان/مراجعة (مين عمل إيه على
// حساب/سجل مين)، وده حجمه صغير نسبيًا؛ سجل الاستخدام ده متوقع يبقى عالي التكرار (كل استدعاء AI
// ولو فشل) وغرضه تحليل التكلفة والاستخدام مش المراجعة الأمنية - خلطهم في نفس الجدول كان هيلوّث
// AuditLog بحجم بيانات غير متجانس الغرض ويبطّئ أي استعلام عليه لاحقًا.
//
// ⚠️ مفيش تتبّع دقيق لعدد الـ Tokens الفعلي هنا بقصد (كان محتاج تعديل كل واجهات/نتائج AI
// الموجودة - IEducationalContentAiClient/IStudyAssistantAiClient - في تغيير أوسع وأخطر).
// بدالها، التكلفة التقديرية في لوحة تحكم الأدمن (راجع GetAiUsageSummaryQuery) بتتحسب من عدد
// الاستدعاءات الناجحة × متوسط تكلفة تقديري لكل استدعاء (قابل للتعديل في appsettings.json) -
// كافي لإعطاء الأدمن إنذار مبكر معقول قبل ما الفاتورة توصله بالمفاجأة، من غير تعقيد إضافي
public class AiUsageLog : BaseEntity
{
    // مفتاح ثابت لكل ميزة - راجع AiUsageFeatureKeys (في Domain/Constants) للقيم المسموحة
    public string FeatureKey { get; set; } = null!;
    public int? UserId { get; set; }
    public User? User { get; set; }
    // "Teacher" أو "Student" - مخزّنة صراحةً (بدل الاعتماد على User.Roles وقت الاستعلام) عشان
    // تقارير الاستخدام تفضل صحيحة تاريخيًا حتى لو دور المستخدم اتغيّر بعد كده
    public string UserRole { get; set; } = null!;
    // false يعني الطلب اتحاول لكن رجع "مش متاح" (مفتاح API مقفول، أو الأدمن عطّل الميزة، أو
    // فشل تحليل رد النموذج...) - مفيش تكلفة فعلية عليه، لكن مهم للأدمن يشوفه كمؤشر طلب فعلي
    public bool WasSuccessful { get; set; }
}
