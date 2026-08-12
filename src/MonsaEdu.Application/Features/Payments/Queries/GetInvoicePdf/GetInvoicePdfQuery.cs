using MediatR;
using Microsoft.EntityFrameworkCore;
using MonsaEdu.Application.Common.Exceptions;
using MonsaEdu.Application.Common.Interfaces;
using MonsaEdu.Domain.Enums;

namespace MonsaEdu.Application.Features.Payments.Queries.GetInvoicePdf;

public record GetInvoicePdfQuery(int PaymentId, int RequestingUserId, bool IsPrivilegedStaff) : IRequest<InvoicePdfFileResult>;

public record InvoicePdfFileResult(byte[] Content, string FileName);

// نفس أسماء طرق الدفع اللي المستخدم شايفها في باقي الواجهة (بدل ما يشوف اسم الـ Enum الإنجليزي خام في فاتورة رسمية)
file static class PaymentMethodDisplay
{
    public static string ToArabic(PaymentMethod method) => method switch
    {
        PaymentMethod.Card => "بطاقة ائتمان/خصم",
        PaymentMethod.Wallet => "محفظة إلكترونية",
        PaymentMethod.VodafoneCash => "فودافون كاش",
        PaymentMethod.BankTransfer => "تحويل بنكي",
        _ => method.ToString()
    };
}

public class GetInvoicePdfQueryHandler : IRequestHandler<GetInvoicePdfQuery, InvoicePdfFileResult>
{
    private readonly IApplicationDbContext _db;
    private readonly IInvoicePdfGenerator _generator;

    public GetInvoicePdfQueryHandler(IApplicationDbContext db, IInvoicePdfGenerator generator)
    {
        _db = db;
        _generator = generator;
    }

    public async Task<InvoicePdfFileResult> Handle(GetInvoicePdfQuery request, CancellationToken cancellationToken)
    {
        var payment = await _db.Payments
            .Include(p => p.User)
            .Include(p => p.Invoice)
            .Include(p => p.Course)
            .Include(p => p.Plan)
            .Include(p => p.Coupon)
            .FirstOrDefaultAsync(p => p.Id == request.PaymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.Payment), request.PaymentId);

        // نفس مبدأ IDOR-Safe المتبع في باقي المشروع: الهوية بتتاخد من التوكن، ومحدش يقدر يحمّل
        // فاتورة عملية دفع مش بتاعته إلا لو عضو إدارة (SuperAdmin/Admin)
        if (payment.UserId != request.RequestingUserId && !request.IsPrivilegedStaff)
            throw new ForbiddenAccessException();

        // الفاتورة (رقم + تاريخ إصدار) بتتنشأ بس لما الدفع ينجح فعليًا (راجع ConfirmPaymentCommand)،
        // فمفيش فاتورة لعملية لسه Pending أو فشلت
        if (payment.Invoice is null)
            throw new NotFoundException(nameof(Domain.Entities.Invoice), request.PaymentId);

        var itemDescription = payment.Course is not null
            ? $"اشتراك في كورس: {payment.Course.Title}" + (payment.Plan is not null ? $" ({payment.Plan.Name})" : "")
            : "عملية دفع - MonsaEdu";

        var data = new InvoicePdfData(
            InvoiceNumber: payment.Invoice.InvoiceNumber,
            IssuedAt: payment.Invoice.IssuedAt,
            CustomerName: payment.User.FullName,
            CustomerEmail: payment.User.Email,
            ItemDescription: itemDescription,
            Amount: payment.Amount,
            Currency: "ج.م",
            PaymentMethod: PaymentMethodDisplay.ToArabic(payment.Method),
            TransactionRef: payment.TransactionRef,
            CouponCode: payment.Coupon?.Code);

        var pdfBytes = _generator.Generate(data);
        var fileName = $"{payment.Invoice.InvoiceNumber}.pdf";

        return new InvoicePdfFileResult(pdfBytes, fileName);
    }
}
