using MonsaEdu.Domain.Common;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Domain.Entities;

public class Role : BaseEntity
{
    public string Name { get; set; } = null!; // SuperAdmin, Admin, Teacher, Student, Parent
    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}

public class Permission : BaseEntity
{
    public string Code { get; set; } = null!;
    public string? Description { get; set; }
}

public class RolePermission
{
    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;
    public int PermissionId { get; set; }
    public Permission Permission { get; set; } = null!;
}

public class User : BaseEntity
{
    public string FullName { get; set; } = null!;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? PasswordHash { get; set; }
    public string? ProfileImageUrl { get; set; }
    public int? GovernorateId { get; set; }
    public Governorate? Governorate { get; set; }
    public int? CenterId { get; set; }
    public Center? Center { get; set; }
    public AuthProviderType AuthProvider { get; set; } = AuthProviderType.Local;
    public bool IsEmailVerified { get; set; }
    public bool IsPhoneVerified { get; set; }
    public bool IsActive { get; set; } = true;

    // مصادقة ثنائية (2FA) عبر كود يُبعت على البريد الإلكتروني وقت تسجيل الدخول. القيمة دي
    // تفضيل اختياري بيقدر أي مستخدم يفعّله بنفسه لأي دور (مفيش أدوار إلزامية حاليًا - راجع
    // Application/Common/Helpers/TwoFactorPolicy لمنطق القرار الفعلي في كل مكان)
    public bool TwoFactorEnabled { get; set; }

    // حذف ذاتي للحساب من المستخدم نفسه (مختلف عن IsActive اللي بيستخدمه الإداري للإيقاف المؤقت
    // القابل للعكس) - إجراء لا رجعة فيه من واجهة المستخدم، بيتزامن مع تصفير البيانات الشخصية
    // (FullName/Email/Phone) في DeleteMyAccountCommand، فيفضل بس صف تاريخي مجهول الهوية
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public Teacher? TeacherProfile { get; set; }
    public Student? StudentProfile { get; set; }
    public Parent? ParentProfile { get; set; }
}

public class UserRole
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;
}

public class OtpCode : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string Code { get; set; } = null!;
    public string Purpose { get; set; } = null!; // EmailVerify, PhoneVerify, PasswordReset
    public DateTime ExpiresAt { get; set; }
    public bool IsUsed { get; set; }
}

public class RefreshToken : BaseEntity
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string Token { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
    public bool IsRevoked { get; set; }

    // معرّف الجلسة/الجهاز - بيفضل ثابت طول عمر الجلسة حتى مع كل تدوير لرمز التحديث (Rotation)
    // عند كل Refresh، عكس Token نفسه اللي بيتغيّر كل مرة. ده اللي بيخلي "إدارة الجلسات النشطة"
    // ممكنة: بنجمّع كل صفوف RefreshToken بنفس SessionId كـ"جلسة واحدة" (راجع GetMySessionsQuery)
    public Guid SessionId { get; set; }
    public string? DeviceInfo { get; set; } // من هيدر User-Agent، مقتطع لأقرب حاجة مفيدة
    public string? IpAddress { get; set; }
}
