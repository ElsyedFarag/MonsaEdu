using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Application.Features.Auth.Commands.ChangePassword;
using MonsaEdu.Application.Features.Auth.Commands.DeleteMyAccount;
using MonsaEdu.Application.Features.Auth.Commands.ForgotPassword;
using MonsaEdu.Application.Features.Auth.Commands.Login;
using MonsaEdu.Application.Features.Auth.Commands.Logout;
using MonsaEdu.Application.Features.Auth.Commands.LogoutAll;
using MonsaEdu.Application.Features.Auth.Commands.RefreshToken;
using MonsaEdu.Application.Features.Auth.Commands.Register;
using MonsaEdu.Application.Features.Auth.Commands.RegisterParent;
using MonsaEdu.Application.Features.Auth.Commands.RegisterTeacher;
using MonsaEdu.Application.Features.Auth.Commands.ResetPassword;
using MonsaEdu.Application.Features.Auth.Commands.RevokeSession;
using MonsaEdu.Application.Features.Auth.Commands.SendEmailVerification;
using MonsaEdu.Application.Features.Auth.Commands.SendPhoneVerification;
using MonsaEdu.Application.Features.Auth.Commands.SocialLogin;
using MonsaEdu.Application.Features.Auth.Commands.UpdateProfile;
using MonsaEdu.Application.Features.Auth.Commands.VerifyEmail;
using MonsaEdu.Application.Features.Auth.Commands.VerifyPhone;
using MonsaEdu.Application.Features.Auth.Commands.VerifyTwoFactor;
using MonsaEdu.Application.Features.Auth.Commands.ResendTwoFactorCode;
using MonsaEdu.Application.Features.Auth.Commands.EnableTwoFactor;
using MonsaEdu.Application.Features.Auth.Commands.DisableTwoFactor;
using MonsaEdu.Application.Features.Auth.Queries.GetMyProfile;
using MonsaEdu.Application.Features.Auth.Queries.GetMySessions;
using MonsaEdu.Application.Features.Auth.Queries.GetVerificationStatus;
using MonsaEdu.Application.Features.Auth.Queries.GetTwoFactorStatus;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    // اسم كوكي توكن التحديث (Refresh Token). بيتحدد هنا مرة واحدة بدل ما يتكرر كنص حر في كل مكان
    private const string RefreshTokenCookieName = "monsaedu_rt";

    // نفس مدة صلاحية الـ Refresh Token في قاعدة البيانات (AddDays(30)) في LoginCommand/RefreshTokenCommand/
    // RegisterCommand/...إلخ. لو غيّرت المدة هناك، غيّرها هنا كمان عشان الكوكي ما تنتهيش قبل/بعد الرمز الفعلي
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(30);

    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;

    public AuthController(ISender mediator, ICurrentUserProfileService profile)
    {
        _mediator = mediator;
        _profile = profile;
    }

    public record RegisterResponse(int UserId, string AccessToken, bool ReferralApplied);
    public record RegisterTeacherResponse(int UserId, int TeacherId, string AccessToken);
    public record RegisterParentResponse(int UserId, int ParentId, string AccessToken);
    public record LoginResponse(int UserId, string FullName, string? AccessToken, IList<string> Roles, bool RequiresTwoFactor);
    public record RefreshResponse(string AccessToken);

    [HttpPost("register")]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<ActionResult<RegisterResponse>> Register(RegisterCommand command)
    {
        var result = await _mediator.Send(command with { DeviceInfo = GetDeviceInfo(), IpAddress = GetClientIp() });
        SetRefreshTokenCookie(result.RefreshToken);
        return Ok(new RegisterResponse(result.UserId, result.AccessToken, result.ReferralApplied));
    }

    [HttpPost("register-teacher")]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<ActionResult<RegisterTeacherResponse>> RegisterTeacher(RegisterTeacherCommand command)
    {
        var result = await _mediator.Send(command with { DeviceInfo = GetDeviceInfo(), IpAddress = GetClientIp() });
        SetRefreshTokenCookie(result.RefreshToken);
        return Ok(new RegisterTeacherResponse(result.UserId, result.TeacherId, result.AccessToken));
    }

    [HttpPost("register-parent")]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<ActionResult<RegisterParentResponse>> RegisterParent(RegisterParentCommand command)
    {
        var result = await _mediator.Send(command with { DeviceInfo = GetDeviceInfo(), IpAddress = GetClientIp() });
        SetRefreshTokenCookie(result.RefreshToken);
        return Ok(new RegisterParentResponse(result.UserId, result.ParentId, result.AccessToken));
    }

    // لو الحساب محتاج 2FA (إلزامي لدوره أو مفعّله بنفسه)، الرد بيرجع RequiresTwoFactor=true
    // من غير أي توكن خالص - مفيش كوكي بيتحط في الحالة دي، لحد ما الفرونت اند يبعت الكود عن
    // طريق /auth/verify-2fa (راجع LoginCommandHandler لمنطق القرار)
    [HttpPost("login")]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<ActionResult<LoginResponse>> Login(LoginCommand command)
    {
        var result = await _mediator.Send(command with { DeviceInfo = GetDeviceInfo(), IpAddress = GetClientIp() });

        if (result.RequiresTwoFactor)
            return Ok(new LoginResponse(result.UserId, result.FullName, null, result.Roles, true));

        SetRefreshTokenCookie(result.RefreshToken!);
        return Ok(new LoginResponse(result.UserId, result.FullName, result.AccessToken, result.Roles, false));
    }

    public record VerifyTwoFactorRequest(int UserId, string Code);

    // إكمال تسجيل الدخول بعد كود الـ 2FA - نفس رد /login بالظبط لكن بتوكنات حقيقية هذه المرة
    [HttpPost("verify-2fa")]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<ActionResult<LoginResponse>> VerifyTwoFactor(VerifyTwoFactorRequest request)
    {
        var result = await _mediator.Send(new VerifyTwoFactorCommand(request.UserId, request.Code, GetDeviceInfo(), GetClientIp()));
        SetRefreshTokenCookie(result.RefreshToken!);
        return Ok(new LoginResponse(result.UserId, result.FullName, result.AccessToken, result.Roles, false));
    }

    public record ResendTwoFactorRequest(int UserId);

    // زر "لم يوصلني الكود" في شاشة الـ 2FA
    [HttpPost("resend-2fa")]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<IActionResult> ResendTwoFactor(ResendTwoFactorRequest request)
    {
        await _mediator.Send(new ResendTwoFactorCodeCommand(request.UserId));
        return NoContent();
    }

    // حالة الـ 2FA للمستخدم الحالي - بيستخدمها الفرونت اند في صفحة الإعدادات الأمنية
    [HttpGet("2fa/status")]
    [Authorize]
    public async Task<ActionResult<TwoFactorStatusDto>> TwoFactorStatus()
    {
        var userId = _profile.RequireUserId();
        return Ok(await _mediator.Send(new GetTwoFactorStatusQuery(userId)));
    }

    [HttpPost("2fa/enable")]
    [Authorize]
    public async Task<IActionResult> EnableTwoFactor()
    {
        var userId = _profile.RequireUserId();
        await _mediator.Send(new EnableTwoFactorCommand(userId));
        return NoContent();
    }

    // بيرفض (راجع DisableTwoFactorCommandHandler) لو الدور من الأدوار الإلزامية (مفيش حاليًا - راجع TwoFactorPolicy)
    [HttpPost("2fa/disable")]
    [Authorize]
    public async Task<IActionResult> DisableTwoFactor()
    {
        var userId = _profile.RequireUserId();
        await _mediator.Send(new DisableTwoFactorCommand(userId));
        return NoContent();
    }

    // توكن التحديث بقى بييجي من كوكي httpOnly بدل الـ Body (الفرونت اند مش شايفه أصلًا عشان يبعته)،
    // فمحتاجين نبنيه يدويًا كـ Command بدل [FromBody] العادي. راجع SetRefreshTokenCookie/RequireCsrfHeader تحت
    // لشرح الحماية من CSRF على النقطة دي بعد ما بقت معتمدة على كوكي بيتبعت تلقائيًا مع الطلب
    [HttpPost("refresh-token")]
    [EnableRateLimiting("RefreshTokenPolicy")]
    public async Task<ActionResult<RefreshResponse>> Refresh()
    {
        if (!RequireCsrfHeader()) return BadRequest("طلب غير صالح.");

        var refreshToken = Request.Cookies[RefreshTokenCookieName];
        if (string.IsNullOrEmpty(refreshToken))
            return Unauthorized("لا توجد جلسة نشطة.");

        var result = await _mediator.Send(new RefreshTokenCommand(refreshToken, GetDeviceInfo(), GetClientIp()));
        SetRefreshTokenCookie(result.RefreshToken);
        return Ok(new RefreshResponse(result.AccessToken));
    }

    // تسجيل الخروج من الجهاز الحالي بس - بيلغي رمز التحديث بتاعه (جاي من الكوكي مش من الـ Body)
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        if (!RequireCsrfHeader()) return BadRequest("طلب غير صالح.");

        var refreshToken = Request.Cookies[RefreshTokenCookieName];
        if (!string.IsNullOrEmpty(refreshToken))
        {
            var userId = _profile.RequireUserId();
            await _mediator.Send(new LogoutCommand(userId, refreshToken));
        }

        ClearRefreshTokenCookie();
        return NoContent();
    }

    public record SessionResponse(string SessionId, string? DeviceInfo, string? IpAddress, DateTime LoginAt, DateTime LastActiveAt, bool IsCurrentSession);

    // قائمة الأجهزة/الجلسات النشطة حاليًا (راجع GetMySessionsQuery) - بنبعت رمز التحديث الحالي
    // (من الكوكي) للاستعلام عشان يقدر يعلّم أي جلسة هي "الجهاز الحالي" بالظبط
    [HttpGet("sessions")]
    [Authorize]
    public async Task<ActionResult<List<SessionResponse>>> GetSessions()
    {
        var userId = _profile.RequireUserId();
        var currentToken = Request.Cookies[RefreshTokenCookieName];
        var sessions = await _mediator.Send(new GetMySessionsQuery(userId, currentToken));
        return Ok(sessions.Select(s => new SessionResponse(
            s.SessionId.ToString(), s.DeviceInfo, s.IpAddress, s.LoginAt, s.LastActiveAt, s.IsCurrentSession)));
    }

    // إلغاء جهاز/جلسة واحدة محددة (عكس logout-all اللي بيلغي كل حاجة دفعة واحدة). لو المستخدم
    // لغى جلسته الحالية بنفسه، الكوكي عنده بيفضل موجود لحد ما الـ Access Token الحالي (قصير
    // العمر أصلًا) ينتهي ويحاول يتجدد فيرفض - نفس تأثير الخروج بس مش فوري، وده مقبول عشان تفادي
    // مسح كوكي المستخدم بالغلط لو كان بيلغي جهاز تاني غير جهازه الحالي
    [HttpDelete("sessions/{sessionId:guid}")]
    [Authorize]
    public async Task<IActionResult> RevokeSession(Guid sessionId)
    {
        var userId = _profile.RequireUserId();
        await _mediator.Send(new RevokeSessionCommand(userId, sessionId));
        return NoContent();
    }

    // تسجيل الخروج من كل الأجهزة - بيلغي كل الجلسات الفعّالة (بما فيها كوكي الجهاز الحالي)
    [HttpPost("logout-all")]
    [Authorize]
    public async Task<IActionResult> LogoutAll()
    {
        var userId = _profile.RequireUserId();
        await _mediator.Send(new LogoutAllCommand(userId));
        ClearRefreshTokenCookie();
        return NoContent();
    }

    public record DeleteMyAccountRequest(string? Password);

    // حذف ذاتي للحساب (لا رجعة فيه) - بيصفّر البيانات الشخصية ويلغي كل الجلسات الفعّالة.
    // راجع DeleteMyAccountCommand للتفاصيل الكاملة عن إيه اللي بيتصفّر وإيه اللي بيفضل كسجل تاريخي
    [HttpPost("delete-my-account")]
    [Authorize]
    public async Task<IActionResult> DeleteMyAccount(DeleteMyAccountRequest request)
    {
        var userId = _profile.RequireUserId();
        await _mediator.Send(new DeleteMyAccountCommand(userId, request.Password));
        ClearRefreshTokenCookie();
        return NoContent();
    }

    // بيحط توكن التحديث في كوكي httpOnly عشان جافاسكريبت (وبالتالي أي هجوم XSS) ميقدرش يقرأه خالص،
    // عكس الوضع القديم اللي كان بيترجع في جسم الـ JSON ويتخزن في localStorage.
    // - Secure=true: مبيتبعتش إلا فوق HTTPS (لازم تشغّل الـ API بـ https محليًا برضو - البروفايل الافتراضي أصلًا كده، راجع launchSettings.json)
    // - SameSite=None: عشان يشتغل حتى لو الفرونت اند شغال على أصل (Origin) مختلف عن الـ API وقت التطوير
    //   (5173 مقابل 5001)؛ مسموح بيه بأمان هنا لأنه HttpOnly + محمي بفحص CSRF إضافي في RequireCsrfHeader()،
    //   وبردو الـ CORS عندنا مقفول على أصول محددة (Cors:AllowedOrigins) مش AllowAnyOrigin.
    // - Path="/api/auth": الكوكي ميتبعتش إلا مع نداءات AuthController، مش مع كل نداء API تاني محتاجش يشوفه
    private void SetRefreshTokenCookie(string refreshToken)
    {
        Response.Cookies.Append(RefreshTokenCookieName, refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Path = "/api/auth",
            Expires = DateTimeOffset.UtcNow.Add(RefreshTokenLifetime)
        });
    }

    private void ClearRefreshTokenCookie()
    {
        Response.Cookies.Delete(RefreshTokenCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.None,
            Path = "/api/auth"
        });
    }

    // حماية بسيطة من CSRF لنقطتي /refresh-token و/logout بعد ما بقوا معتمدين على كوكي بيتبعت تلقائيًا
    // مع أي طلب من المتصفح (حتى لو جاي من موقع تاني). بنطلب هيدر مخصص (X-Requested-With) موجود -
    // متصفح مش بيقدر يضيفه في طلب Cross-Site "بسيط" (زي إرسال Form عادي) من غير Preflight،
    // والـ Preflight ده هيترفض أصلًا لو الأصل (Origin) مش من ضمن Cors:AllowedOrigins المسموح بيها.
    // ده مش بديل عن HttpOnly/Secure/SameSite - ده طبقة حماية إضافية (Defense in Depth)
    private bool RequireCsrfHeader() => Request.Headers["X-Requested-With"] == "XMLHttpRequest";

    // بيانات الجهاز/الشبكة بتتقرا من الطلب نفسه على السيرفر (مش من الـ Body اللي بيبعته العميل)
    // عشان محدش يقدر يزوّرها - بتتحط في RefreshToken وقت إنشاء/تدوير الجلسة لعرضها لاحقًا في
    // "الجلسات النشطة" (راجع GetMySessionsQuery)
    private string? GetDeviceInfo() => Request.Headers.UserAgent.ToString() is { Length: > 0 } ua ? ua : null;

    private string? GetClientIp() => HttpContext.Connection.RemoteIpAddress?.ToString();

    [HttpPost("forgot-password")]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordCommand command)
    {
        await _mediator.Send(command);
        return NoContent();
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<IActionResult> ResetPassword(ResetPasswordCommand command)
    {
        await _mediator.Send(command);
        return NoContent();
    }

    public record SocialLoginResponse(
        bool NeedsProfileCompletion, string? SuggestedFullName,
        int? UserId, string? FullName, string? AccessToken, IList<string>? Roles);

    [HttpPost("social-login")]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<ActionResult<SocialLoginResponse>> SocialLogin(SocialLoginCommand command)
    {
        var result = await _mediator.Send(command with { DeviceInfo = GetDeviceInfo(), IpAddress = GetClientIp() });

        // لو المستخدم محتاج يكمّل بياناته الأول (طالب جديد لسه ما اختارش المرحلة الدراسية)،
        // النتيجة بترجع من غير أي توكنات أصلًا - مفيش حساب اتعمل لحد دلوقتي، فمفيش كوكي نحطها
        if (!result.NeedsProfileCompletion && result.RefreshToken is not null)
            SetRefreshTokenCookie(result.RefreshToken);

        return Ok(new SocialLoginResponse(
            result.NeedsProfileCompletion, result.SuggestedFullName,
            result.UserId, result.FullName, result.AccessToken, result.Roles));
    }

    // ===== الملف الشخصي =====

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<MyProfileDto>> Me()
    {
        var userId = _profile.RequireUserId();
        return Ok(await _mediator.Send(new GetMyProfileQuery(userId)));
    }

    public record UpdateProfileRequest(string FullName, string? ProfileImageUrl);

    [HttpPut("profile")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile(UpdateProfileRequest request)
    {
        var userId = _profile.RequireUserId();
        await _mediator.Send(new UpdateProfileCommand(userId, request.FullName, request.ProfileImageUrl));
        return NoContent();
    }

    public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

    [HttpPost("change-password")]
    [Authorize]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var userId = _profile.RequireUserId();
        await _mediator.Send(new ChangePasswordCommand(userId, request.CurrentPassword, request.NewPassword));
        return NoContent();
    }

    // ===== تأكيد البريد الإلكتروني ورقم الهاتف =====

    [HttpGet("verification-status")]
    [Authorize]
    public async Task<ActionResult<VerificationStatusDto>> VerificationStatus()
    {
        var userId = _profile.RequireUserId();
        return Ok(await _mediator.Send(new GetVerificationStatusQuery(userId)));
    }

    [HttpPost("send-email-verification")]
    [Authorize]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<IActionResult> SendEmailVerification()
    {
        var userId = _profile.RequireUserId();
        await _mediator.Send(new SendEmailVerificationCommand(userId));
        return NoContent();
    }

    public record VerifyCodeRequest(string Code);

    [HttpPost("verify-email")]
    [Authorize]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<IActionResult> VerifyEmail(VerifyCodeRequest request)
    {
        var userId = _profile.RequireUserId();
        await _mediator.Send(new VerifyEmailCommand(userId, request.Code));
        return NoContent();
    }

    [HttpPost("send-phone-verification")]
    [Authorize]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<IActionResult> SendPhoneVerification()
    {
        var userId = _profile.RequireUserId();
        await _mediator.Send(new SendPhoneVerificationCommand(userId));
        return NoContent();
    }

    [HttpPost("verify-phone")]
    [Authorize]
    [EnableRateLimiting("AuthPolicy")]
    public async Task<IActionResult> VerifyPhone(VerifyCodeRequest request)
    {
        var userId = _profile.RequireUserId();
        await _mediator.Send(new VerifyPhoneCommand(userId, request.Code));
        return NoContent();
    }
}
