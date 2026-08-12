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
