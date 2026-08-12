using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Api.Middleware;

namespace MonsaEdu.Api.Controllers;

// صفحة دخول بسيطة (HTML عادي، من غير أي اعتماد على الفرونت اند) مخصصة بس للوصول للوحة تحكم
// Hangfire (/hangfire) عن طريق متصفح عادي. راجع الشرح في HangfireDashboardAuthorizationFilter.
// نفس بيانات دخول حساب الإدارة العادي (Email/Phone + كلمة المرور)، لكن بيتحقق كمان إن الدور
// Admin/SuperAdmin قبل ما يدي الكوكي - مفيش أي طريقة تانية توصل بيها للداشبورد.
[ApiController]
[Route("hangfire-login")]
[EnableRateLimiting("AuthPolicy")]
public class HangfireAuthController : ControllerBase
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _hasher;

    public HangfireAuthController(IApplicationDbContext db, IPasswordHasher hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    [HttpGet]
    public ContentResult LoginPage([FromQuery] bool error = false)
    {
        var errorHtml = error
            ? "<p style=\"color:#dc2626;margin:0 0 16px\">بيانات الدخول غير صحيحة، أو الحساب مش إدارة.</p>"
            : "";

        var html = $$"""
            <!DOCTYPE html>
            <html lang="ar" dir="rtl">
            <head>
                <meta charset="utf-8" />
                <title>دخول لوحة المهام المجدولة - MonsaEdu</title>
                <meta name="robots" content="noindex, nofollow" />
                <style>
                    body { font-family: system-ui, sans-serif; background: #0f172a; color: #0f172a;
                           display: flex; align-items: center; justify-content: center; min-height: 100vh; margin: 0; }
                    form { background: #fff; padding: 32px; border-radius: 12px; width: 320px; box-shadow: 0 10px 30px rgba(0,0,0,.3); }
                    h1 { font-size: 18px; margin: 0 0 20px; }
                    label { display: block; font-size: 13px; margin-bottom: 6px; color: #475569; }
                    input { width: 100%; padding: 10px; margin-bottom: 16px; border: 1px solid #cbd5e1; border-radius: 8px; box-sizing: border-box; font-size: 14px; }
                    button { width: 100%; padding: 10px; background: #4f46e5; color: #fff; border: none; border-radius: 8px; font-size: 14px; cursor: pointer; }
                    button:hover { background: #4338ca; }
                </style>
            </head>
            <body>
                <form method="post" action="/hangfire-login">
                    <h1>دخول لوحة المهام المجدولة</h1>
                    {{errorHtml}}
                    <label for="identifier">البريد الإلكتروني أو الهاتف</label>
                    <input id="identifier" name="identifier" type="text" autocomplete="username" required autofocus />
                    <label for="password">كلمة المرور</label>
                    <input id="password" name="password" type="password" autocomplete="current-password" required />
                    <button type="submit">دخول</button>
                </form>
            </body>
            </html>
            """;

        return Content(html, "text/html; charset=utf-8");
    }

    [HttpPost]
    [Consumes("application/x-www-form-urlencoded")]
    public async Task<IActionResult> Login([FromForm] string identifier, [FromForm] string password)
    {
        var user = await _db.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Email == identifier || u.Phone == identifier);

        var roles = user?.UserRoles.Select(ur => ur.Role.Name).ToList() ?? new List<string>();
        var isAdmin = roles.Contains("Admin") || roles.Contains("SuperAdmin");

        if (user is null || user.PasswordHash is null || !_hasher.Verify(password, user.PasswordHash)
            || !user.IsActive || !isAdmin)
        {
            return Redirect("/hangfire-login?error=true");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName)
        };
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var identity = new ClaimsIdentity(claims, HangfireDashboardAuthorizationFilter.CookieScheme);
        await HttpContext.SignInAsync(
            HangfireDashboardAuthorizationFilter.CookieScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = false,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(4)
            });

        return Redirect("/hangfire");
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(HangfireDashboardAuthorizationFilter.CookieScheme);
        return Redirect("/hangfire-login");
    }
}
