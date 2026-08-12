namespace MonsaEdu.Domain.Constants;

// أكواد الصلاحيات الدقيقة (Fine-Grained Permissions) - مصدر واحد للحقيقة بيتشارك فيه:
// 1) DataSeeder (بيزرع الصلاحيات دي في جدول Permissions ويربطها بالأدوار عبر RolePermission)
// 2) JwtService (بيحطها كـ Claims في التوكن وقت تسجيل الدخول/التسجيل/تجديد التوكن)
// 3) Program.cs (بيعرّف Authorization Policy لكل كود منها، بيتحقق من وجود الـ Claim)
// كده لو حبيت تضيف كود صلاحية جديد أو تغيّر اللي موجود، بتغيّره في مكان واحد بس هنا
public static class PermissionCodes
{
    public const string UsersManage = "users.manage";
    public const string GovernoratesManage = "governorates.manage";
    public const string CoursesCreate = "courses.create";
    public const string CoursesPublish = "courses.publish";
    public const string CoursesManageOwn = "courses.manage_own";
    public const string LessonsManageOwn = "lessons.manage_own";
    public const string LiveSessionsManageOwn = "livesessions.manage_own";
    public const string ExamsManageOwn = "exams.manage_own";
    public const string AssignmentsManageOwn = "assignments.manage_own";
    public const string PaymentsManage = "payments.manage";
    public const string CouponsManage = "coupons.manage";
    public const string WithdrawalsApprove = "withdrawals.approve";
    public const string ReportsView = "reports.view";

    // كل الأكواد مجمّعة في مكان واحد - يستخدمها DataSeeder لإنشاء صفوف Permission،
    // ويستخدمها Program.cs لتسجيل Policy تلقائي لكل كود من غير ما نكررهم يدويًا
    public static readonly IReadOnlyList<string> All = new[]
    {
        UsersManage, GovernoratesManage,
        CoursesCreate, CoursesPublish, CoursesManageOwn,
        LessonsManageOwn, LiveSessionsManageOwn,
        ExamsManageOwn, AssignmentsManageOwn,
        PaymentsManage, CouponsManage, WithdrawalsApprove,
        ReportsView
    };
}
