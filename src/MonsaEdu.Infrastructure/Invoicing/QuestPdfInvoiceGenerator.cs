using MonsaEdu.Application.Common.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MonsaEdu.Infrastructure.Invoicing;

// توليد فاتورة PDF فعلية بعد أي عملية دفع ناجحة. مكتبة QuestPDF مجانية بالكامل هنا (منظمة إيراداتها
// السنوية أقل من مليون دولار حسب ترخيصها الحالي - Community License)، ومفيهاش أي اعتماد على أدوات
// خارجية (زي wkhtmltopdf) فبتشتغل على أي بيئة استضافة عادية من غير إعدادات إضافية.
public class QuestPdfInvoiceGenerator : IInvoicePdfGenerator
{
    static QuestPdfInvoiceGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Generate(InvoicePdfData data)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(11));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(c =>
                        {
                            c.Item().Text("MonsaEdu").FontSize(22).Bold();
                            c.Item().Text("منصة تعليمية إلكترونية").FontSize(10).FontColor(Colors.Grey.Darken1);
                        });

                        row.ConstantItem(180).Column(c =>
                        {
                            c.Item().AlignRight().Text("فاتورة / Invoice").FontSize(16).Bold();
                            c.Item().AlignRight().Text($"رقم: {data.InvoiceNumber}").FontSize(10);
                            c.Item().AlignRight().Text($"التاريخ: {data.IssuedAt:yyyy-MM-dd HH:mm}").FontSize(10);
                        });
                    });

                    col.Item().PaddingTop(10).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                });

                page.Content().PaddingVertical(20).Column(col =>
                {
                    col.Spacing(15);

                    col.Item().Background(Colors.Grey.Lighten4).Padding(12).Column(c =>
                    {
                        c.Item().Text("بيانات العميل").Bold();
                        c.Item().Text(data.CustomerName);
                        if (!string.IsNullOrWhiteSpace(data.CustomerEmail))
                            c.Item().Text(data.CustomerEmail).FontColor(Colors.Grey.Darken1);
                    });

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(1);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Darken2).Padding(8)
                                .Text("الوصف").FontColor(Colors.White).Bold();
                            header.Cell().Background(Colors.Grey.Darken2).Padding(8)
                                .AlignRight().Text("المبلغ").FontColor(Colors.White).Bold();
                        });

                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(8).Text(data.ItemDescription);
                        table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(8)
                            .AlignRight().Text($"{data.Amount:0.00} {data.Currency}");
                    });

                    if (!string.IsNullOrWhiteSpace(data.CouponCode))
                        col.Item().Text($"كوبون الخصم المُطبَّق: {data.CouponCode}").FontColor(Colors.Grey.Darken1).FontSize(10);

                    col.Item().AlignLeft().PaddingTop(10).Column(c =>
                    {
                        c.Item().Row(row =>
                        {
                            row.RelativeItem().Text("الإجمالي المدفوع").Bold();
                            row.ConstantItem(150).AlignRight().Text($"{data.Amount:0.00} {data.Currency}").Bold().FontSize(14);
                        });
                    });

                    col.Item().PaddingTop(10).Column(c =>
                    {
                        c.Item().Text($"طريقة الدفع: {data.PaymentMethod}").FontSize(10);
                        if (!string.IsNullOrWhiteSpace(data.TransactionRef))
                            c.Item().Text($"مرجع العملية: {data.TransactionRef}").FontSize(10);
                    });
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("هذه فاتورة تم إصدارها إلكترونيًا ولا تحتاج توقيع أو ختم - MonsaEdu")
                        .FontSize(9).FontColor(Colors.Grey.Darken1);
                });
            });
        });

        return document.GeneratePdf();
    }
}
