namespace MonsaEdu.Application.Common.Interfaces;

// بيانات الفاتورة اللي محتاجينها لتوليد الـ PDF - مقصود إنها Plain DTO عشان طبقة Application
// متعرفش ولا تعتمد على أي مكتبة PDF بعينها (نفس مبدأ Clean Architecture المتبع في باقي المشروع،
// راجع IFileStorageService كمثال مشابه)
public record InvoicePdfData(
    string InvoiceNumber,
    DateTime IssuedAt,
    string CustomerName,
    string? CustomerEmail,
    string ItemDescription,
    decimal Amount,
    string Currency,
    string PaymentMethod,
    string? TransactionRef,
    string? CouponCode);

public interface IInvoicePdfGenerator
{
    byte[] Generate(InvoicePdfData data);
}
