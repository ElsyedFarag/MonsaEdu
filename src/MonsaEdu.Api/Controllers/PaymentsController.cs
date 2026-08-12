using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using MonsaEdu.Api.Common;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Constants;
using MonsaEdu.Application.Features.Payments.Commands.ConfirmOfflinePayment;
using MonsaEdu.Application.Features.Payments.Commands.ConfirmPayment;
using MonsaEdu.Application.Features.Payments.Commands.CreateCoupon;
using MonsaEdu.Application.Features.Payments.Commands.InitiatePayment;
using MonsaEdu.Application.Features.Payments.Commands.ProcessWithdraw;
using MonsaEdu.Application.Features.Payments.Commands.RefundPayment;
using MonsaEdu.Application.Features.Payments.Commands.RequestWithdraw;
using MonsaEdu.Application.Features.Payments.Commands.ToggleCouponActive;
using MonsaEdu.Application.Features.Payments.Queries.GetCoupons;
using MonsaEdu.Application.Features.Payments.Queries.GetInvoicePdf;
using MonsaEdu.Application.Features.Payments.Queries.GetPaymentsForAdmin;
using MonsaEdu.Application.Features.Payments.Queries.GetPaymentStatus;
using MonsaEdu.Application.Features.Payments.Queries.GetStudentPayments;
using MonsaEdu.Application.Features.Payments.Queries.GetTeacherEarnings;
using MonsaEdu.Application.Features.Payments.Queries.GetWithdrawRequests;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly ICurrentUserProfileService _profile;
    private readonly IPaymentGatewayClient _gateway;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(ISender mediator, ICurrentUserProfileService profile, IPaymentGatewayClient gateway, ILogger<PaymentsController> logger)
    {
        _mediator = mediator;
        _profile = profile;
        _gateway = gateway;
        _logger = logger;
    }

    public record InitiatePaymentRequest(int CourseId, int PlanId, PaymentMethod Method, string? CouponCode, bool UseWalletCredit = false);

    [HttpPost("initiate")]
    [Authorize(Policy = "StudentOnly")]
    public async Task<ActionResult<InitiatePaymentResult>> Initiate(InitiatePaymentRequest request)
    {
        var userId = _profile.RequireUserId();
        var studentId = await _profile.RequireStudentIdAsync();
        var command = new InitiatePaymentCommand(
            userId, studentId, request.CourseId, request.PlanId, request.Method, request.CouponCode, request.UseWalletCredit);
        return Ok(await _mediator.Send(command));
    }

    [HttpGet("{id:int}/status")]
    [Authorize]
    public async Task<ActionResult<PaymentStatusDto>> GetStatus(int id)
    {
        var userId = _profile.RequireUserId();
        return Ok(await _mediator.Send(new GetPaymentStatusQuery(id, userId)));
    }

    // نقطة استدعاء بوابة الدفع الحقيقية (Paymob Webhook) - مش بتعتمد على JWT المستخدم لأنها بتتنادى من سيرفر البوابة نفسه.
    // بنتحقق من توقيع HMAC قبل قبول أي بيانات، وبنستخرج رقم عملية الدفع عندنا من merchant_order_id الموقّع
    // (مش من أي قيمة بيبعتها أي طرف تاني مباشرة) - عشان محدش يقدر يزوّر عملية دفع ناجحة
    [HttpPost("confirm")]
    [AllowAnonymous]
    public async Task<IActionResult> Confirm()
    {
        using var reader = new StreamReader(Request.Body);
        var rawBody = await reader.ReadToEndAsync();
        var receivedHmac = Request.Query["hmac"].FirstOrDefault();

        var result = _gateway.VerifyAndParseCallback(rawBody, receivedHmac);
        if (result is null)
        {
            _logger.LogWarning("استدعاء Webhook دفع مرفوض: توقيع غير صالح أو بيانات غير قابلة للتحليل");
            return BadRequest();
        }

        await _mediator.Send(new ConfirmPaymentCommand(result.PaymentId, result.TransactionId, result.Success));
        return NoContent();
    }

    [HttpPost("{id:int}/confirm-offline")]
    [Authorize(Policy = PermissionCodes.PaymentsManage)]
    public async Task<IActionResult> ConfirmOffline(int id, [FromBody] ConfirmOfflinePaymentRequest request)
    {
        await _mediator.Send(new ConfirmOfflinePaymentCommand(id, request.ReferenceNote, request.Success));
        return NoContent();
    }

    public record ConfirmOfflinePaymentRequest(string ReferenceNote, bool Success);

    [HttpGet]
    [Authorize(Policy = PermissionCodes.PaymentsManage)]
    public async Task<ActionResult<List<AdminPaymentItemDto>>> GetAll([FromQuery] PaymentStatus? status)
        => Ok(await _mediator.Send(new GetPaymentsForAdminQuery(status)));

    public record RefundPaymentRequest(string Reason);

    // استرجاع قيمة عملية دفع ناجحة (Refund) - إجراء إداري بيلغي الاشتراك المرتبط ويسترجع
    // نصيب المدرس من محفظته (راجع RefundPaymentCommand للتفاصيل الكاملة والملاحظات المهمة)
    [HttpPost("{id:int}/refund")]
    [Authorize(Policy = PermissionCodes.PaymentsManage)]
    public async Task<IActionResult> Refund(int id, RefundPaymentRequest request)
    {
        var adminUserId = _profile.RequireUserId();
        await _mediator.Send(new RefundPaymentCommand(id, adminUserId, request.Reason));
        return NoContent();
    }

    [HttpGet("my-payments")]
    [Authorize]
    public async Task<ActionResult<List<PaymentHistoryItemDto>>> GetMyPayments()
    {
        var userId = _profile.RequireUserId();
        return Ok(await _mediator.Send(new GetStudentPaymentsQuery(userId)));
    }

    // تحميل فاتورة PDF لعملية دفع ناجحة - صاحب العملية نفسه، أو عضو إدارة (Admin/SuperAdmin) بس
    [HttpGet("{id:int}/invoice")]
    [Authorize]
    public async Task<IActionResult> DownloadInvoice(int id)
    {
        var userId = _profile.RequireUserId();
        var isPrivilegedStaff = User.IsInRole("SuperAdmin") || User.IsInRole("Admin");
        var result = await _mediator.Send(new GetInvoicePdfQuery(id, userId, isPrivilegedStaff));
        return File(result.Content, "application/pdf", result.FileName);
    }

    [HttpPost("coupons")]
    [Authorize(Policy = PermissionCodes.CouponsManage)]
    public async Task<ActionResult<int>> CreateCoupon(CreateCouponCommand command)
        => Ok(await _mediator.Send(command));

    [HttpGet("coupons")]
    [Authorize(Policy = PermissionCodes.CouponsManage)]
    public async Task<ActionResult<List<CouponItemDto>>> GetCoupons()
        => Ok(await _mediator.Send(new GetCouponsQuery()));

    [HttpPut("coupons/{id:int}/toggle-active")]
    [Authorize(Policy = PermissionCodes.CouponsManage)]
    public async Task<IActionResult> ToggleCouponActive(int id, [FromQuery] bool isActive)
    {
        await _mediator.Send(new ToggleCouponActiveCommand(id, isActive));
        return NoContent();
    }

    [HttpGet("my-earnings")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<TeacherEarningsDto>> GetMyEarnings()
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        return Ok(await _mediator.Send(new GetTeacherEarningsQuery(teacherId)));
    }

    public record RequestWithdrawRequest(decimal Amount, string Method, string AccountDetails);

    [HttpPost("withdrawals")]
    [Authorize(Policy = "TeacherOnly")]
    public async Task<ActionResult<int>> RequestWithdraw(RequestWithdrawRequest request)
    {
        var teacherId = await _profile.RequireTeacherIdAsync();
        var command = new RequestWithdrawCommand(teacherId, request.Amount, request.Method, request.AccountDetails);
        return Ok(await _mediator.Send(command));
    }

    [HttpGet("withdrawals")]
    [Authorize(Policy = PermissionCodes.WithdrawalsApprove)]
    public async Task<ActionResult<List<WithdrawRequestItemDto>>> GetWithdrawals([FromQuery] WithdrawStatus? status)
        => Ok(await _mediator.Send(new GetWithdrawRequestsQuery(status)));

    [HttpGet("withdrawals/export")]
    [Authorize(Policy = PermissionCodes.WithdrawalsApprove)]
    public async Task<IActionResult> ExportWithdrawals([FromQuery] WithdrawStatus? status)
    {
        var withdrawals = await _mediator.Send(new GetWithdrawRequestsQuery(status));
        var csv = CsvExporter.ToCsvBytes(
            ["المعرف", "المدرّس", "المبلغ", "طريقة السحب", "الحالة", "تاريخ الطلب"],
            withdrawals.Select(w => (IReadOnlyList<string?>)
            [
                w.Id.ToString(), w.TeacherName, w.Amount.ToString("0.##"), w.Method,
                w.Status.ToString(), w.RequestedAt.ToString("yyyy-MM-dd")
            ]));
        return File(csv, "text/csv", $"withdrawals-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    [HttpPut("withdrawals/{id:int}/process")]
    [Authorize(Policy = PermissionCodes.WithdrawalsApprove)]
    public async Task<IActionResult> ProcessWithdraw(int id, [FromQuery] WithdrawStatus newStatus)
    {
        await _mediator.Send(new ProcessWithdrawCommand(id, newStatus));
        return NoContent();
    }
}
