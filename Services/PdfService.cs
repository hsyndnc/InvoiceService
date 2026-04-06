using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using InvoiceService.Models;

namespace InvoiceService.Services;

public class PdfService
{
    public byte[] GenerateInvoicePdf(InvoiceDocument doc)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(10).FontFamily("Arial"));

                page.Header().Element(ComposeHeader);
                page.Content().Element(content => ComposeContent(content, doc));
                page.Footer().Element(ComposeFooter);
            });
        }).GeneratePdf();
    }

    // ─── Header ──────────────────────────────────────────────────────────────
    private void ComposeHeader(IContainer container)
    {
        container.Row(row =>
        {
            row.RelativeItem().Column(col =>
            {
                col.Item().Text("NORTHWIND TRADERS")
                    .FontSize(22).Bold().FontColor("#2E75B6");
                col.Item().Text("Fatura / Invoice")
                    .FontSize(13).FontColor("#666666");
            });

            row.ConstantItem(160).Column(col =>
            {
                col.Item().AlignRight().Text(text =>
                {
                    text.Span("Fatura No: ").Bold();
                    text.Span("INV-XXXX").FontColor("#2E75B6");
                });
                col.Item().AlignRight().Text(text =>
                {
                    text.Span("Tarih: ").Bold();
                    text.Span(DateTime.Now.ToString("dd.MM.yyyy"));
                });
            });
        });
    }

    // ─── Content ─────────────────────────────────────────────────────────────
    private void ComposeContent(IContainer container, InvoiceDocument doc)
    {
        container.Column(col =>
        {
            col.Spacing(16);

            // Müşteri + Kargo bilgisi yan yana
            col.Item().Row(row =>
            {
                row.RelativeItem().Border(0.5f).BorderColor("#DDDDDD")
                    .Padding(12).Column(c =>
                    {
                        c.Item().Text("MÜŞTERİ BİLGİLERİ").Bold().FontSize(9).FontColor("#666666");
                        c.Item().PaddingTop(6).Text(doc.CustomerName).Bold().FontSize(11);
                        c.Item().Text(doc.CustomerAddress).FontColor("#444444");
                        c.Item().Text($"{doc.CustomerCity}, {doc.CustomerCountry}").FontColor("#444444");
                    });

                row.ConstantItem(16);

                row.RelativeItem().Border(0.5f).BorderColor("#DDDDDD")
                    .Padding(12).Column(c =>
                    {
                        c.Item().Text("KARGO BİLGİLERİ").Bold().FontSize(9).FontColor("#666666");
                        c.Item().PaddingTop(6).Text(doc.ShipName).Bold().FontSize(11);
                        c.Item().Text(doc.ShipAddress).FontColor("#444444");
                        c.Item().Text($"{doc.ShipCity}, {doc.ShipCountry}").FontColor("#444444");
                        c.Item().PaddingTop(4).Text(text =>
                        {
                            text.Span("Kargo: ").Bold();
                            text.Span(doc.ShipperName);
                        });
                    });
            });

            // Sipariş bilgisi
            col.Item().Background("#F2F7FC").Padding(10).Row(row =>
            {
                row.RelativeItem().Text(text =>
                {
                    text.Span("Sipariş No: ").Bold();
                    text.Span(doc.OrderId.ToString());
                });
                row.RelativeItem().Text(text =>
                {
                    text.Span("Sipariş Tarihi: ").Bold();
                    text.Span(doc.OrderDate.ToString("dd.MM.yyyy"));
                });
                row.RelativeItem().Text(text =>
                {
                    text.Span("Fatura No: ").Bold();
                    text.Span(doc.InvoiceNumber).FontColor("#2E75B6");
                });
            });

            // Ürün tablosu
            col.Item().Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.RelativeColumn(4); // Ürün adı
                    cols.RelativeColumn(1); // Miktar
                    cols.RelativeColumn(2); // Birim fiyat
                    cols.RelativeColumn(1); // İndirim
                    cols.RelativeColumn(2); // Toplam
                });

                // Tablo header
                static IContainer HeaderCell(IContainer c) =>
                    c.Background("#2E75B6").Padding(8);

                table.Header(header =>
                {
                    header.Cell().Element(HeaderCell).Text("Ürün").Bold().FontColor(Colors.White);
                    header.Cell().Element(HeaderCell).AlignCenter().Text("Adet").Bold().FontColor(Colors.White);
                    header.Cell().Element(HeaderCell).AlignRight().Text("Birim Fiyat").Bold().FontColor(Colors.White);
                    header.Cell().Element(HeaderCell).AlignCenter().Text("İndirim").Bold().FontColor(Colors.White);
                    header.Cell().Element(HeaderCell).AlignRight().Text("Tutar").Bold().FontColor(Colors.White);
                });

                // Ürün satırları
                for (int i = 0; i < doc.Items.Count; i++)
                {
                    var item = doc.Items[i];
                    var bg = i % 2 == 0 ? Colors.White : "#F8FBFE";

                    static IContainer RowCell(IContainer c, string bg) =>
                        c.Background(bg).BorderBottom(0.5f).BorderColor("#EEEEEE").Padding(8);

                    table.Cell().Element(c => RowCell(c, bg)).Text(item.ProductName);
                    table.Cell().Element(c => RowCell(c, bg)).AlignCenter().Text(item.Quantity.ToString());
                    table.Cell().Element(c => RowCell(c, bg)).AlignRight().Text($"${item.UnitPrice:F2}");
                    table.Cell().Element(c => RowCell(c, bg)).AlignCenter()
                        .Text(item.Discount > 0 ? $"%{item.Discount * 100:F0}" : "-");
                    table.Cell().Element(c => RowCell(c, bg)).AlignRight().Text($"${item.LineTotal:F2}");
                }
            });

            // Toplam hesabı
            col.Item().AlignRight().Width(220).Column(totals =>
            {
                totals.Item().Row(row =>
                {
                    row.RelativeItem().Text("Ara Toplam:").Bold();
                    row.ConstantItem(80).AlignRight().Text($"${doc.Subtotal:F2}");
                });
                totals.Item().Row(row =>
                {
                    row.RelativeItem().Text($"KDV (%{doc.VatRate * 100:F0}):").Bold();
                    row.ConstantItem(80).AlignRight().Text($"${doc.VatAmount:F2}");
                });
                totals.Item().Background("#2E75B6").Padding(8).Row(row =>
                {
                    row.RelativeItem().Text("GENEL TOPLAM:").Bold().FontColor(Colors.White);
                    row.ConstantItem(80).AlignRight().Text($"${doc.Total:F2}").Bold().FontColor(Colors.White);
                });
            });
        });
    }

    // ─── Footer ──────────────────────────────────────────────────────────────
    private void ComposeFooter(IContainer container)
    {
        container.BorderTop(0.5f).BorderColor("#DDDDDD").PaddingTop(8).Row(row =>
        {
            row.RelativeItem().Text("Northwind Traders — northwind@example.com")
                .FontSize(8).FontColor("#999999");
            row.ConstantItem(80).AlignRight().Text(text =>
            {
                text.CurrentPageNumber().FontSize(8).FontColor("#999999");
                text.Span(" / ").FontSize(8).FontColor("#999999");
                text.TotalPages().FontSize(8).FontColor("#999999");
            });
        });
    }
}
