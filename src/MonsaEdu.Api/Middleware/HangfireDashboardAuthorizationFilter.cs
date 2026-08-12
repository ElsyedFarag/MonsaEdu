using Hangfire.Dashboard;
using Microsoft.AspNetCore.Authentication;

namespace MonsaEdu.Api.Middleware;

// بيقصر الوصول للوحة تحكم Hangfire (/hangfire) على الإدارة بس - من غيرها أي حد يقدر يشوف/يتحكم
// في المهام المجدولة، وده مش مقبول أبدًا في بيئة إنتاج حقيقية.
//
// ملحوظة: المصادقة العادية في التطبيق كلها JWT في الـ Authorization Header (مخزّن في localStorage
// بالفرونت اند)، لكن متصفح بيفتح /hangfire مباشرة (Navigation عادي) مش بيبعت أي Header مخصّص.
// عشان كده بنستخدم سكيم مصادقة منفصل بـ Cookie (اتسجّل في Program.cs باسم "HangfireCookie")،
// بيتحط بعد تسجيل دخول ناجح على /hangfire-login (راجع HangfireAuthController) - ده بيخلي فتح
// الصفحة من متصفح عادي يشتغل زي أي تطبيق ويب تقليدي.
public class HangfireDashboardAuthorizationFilter : IDashboardAuthorizationFilter
{
    public const string CookieScheme = "HangfireCookie";

    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();

        var result = httpContext.AuthenticateAsync(CookieScheme).GetAwaiter().GetResult();
        var principal = result.Succeeded ? result.Principal : null;

        return principal?.Identity?.IsAuthenticated == true
            && (principal.IsInRole("Admin") || principal.IsInRole("SuperAdmin"));
    }
}
