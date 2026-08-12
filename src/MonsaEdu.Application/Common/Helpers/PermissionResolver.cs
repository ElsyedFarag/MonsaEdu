using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;

namespace MonsaEdu.Application.Common.Helpers;

// بيجيب كل أكواد الصلاحيات (Permission.Code) المرتبطة بمجموعة أدوار معيّنة، عن طريق جدول
// الربط RolePermission. بتستخدمها كل أوامر تسجيل الدخول/التسجيل/تجديد التوكن (راجع مجلد
// Features/Auth/Commands) قبل ما تولّد الـ JWT، عشان تحط الصلاحيات كـ Claims جوه التوكن -
// وده اللي بيخلي Program.cs يقدر يعمل Authorization Policy دقيق لكل صلاحية (راجع PermissionCodes)
// بدل ما يتحقق من اسم الدور بس
public static class PermissionResolver
{
    public static async Task<IList<string>> GetPermissionCodesAsync(
        IApplicationDbContext db, IList<string> roleNames, CancellationToken cancellationToken = default)
    {
        if (roleNames.Count == 0) return Array.Empty<string>();

        return await db.Roles
            .Where(r => roleNames.Contains(r.Name))
            .SelectMany(r => r.RolePermissions.Select(rp => rp.Permission.Code))
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
