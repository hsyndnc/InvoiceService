using Microsoft.EntityFrameworkCore;
using InvoiceService.Data;
using InvoiceService.Events;
using InvoiceService.Models;

namespace InvoiceService.Services;

public class InvoiceService
{
    private readonly NorthwindContext _db;
    private readonly PdfService _pdfService;
    private readonly IInvoiceEventHandler _eventHandler;
    private readonly ILogger<InvoiceService> _logger;

    public InvoiceService(
        NorthwindContext db,
        PdfService pdfService,
        IInvoiceEventHandler eventHandler,
        ILogger<InvoiceService> logger)
    {
        _db = db;
        _pdfService = pdfService;
        _eventHandler = eventHandler;
        _logger = logger;
    }

    public async Task<InvoiceResponse> GenerateAsync(InvoiceRequest request)
    {
        // Aynı order için fatura zaten oluşturulmuş mu?
        var existing = await _db.Invoices.FirstOrDefaultAsync(i => i.OrderId == request.OrderId);
        if (existing != null)
        {
            _logger.LogWarning("OrderId {OrderId} için fatura zaten mevcut: {InvoiceNumber}", request.OrderId, existing.InvoiceNumber);
            return new InvoiceResponse
            {
                Success = true,
                InvoiceId = existing.Id,
                InvoiceNumber = existing.InvoiceNumber,
                DownloadUrl = $"/api/invoice/{existing.Id}/pdf"
            };
        }

        // Gelen veriyi faturaya dönüştürüyoruz
        var doc = new InvoiceDocument
        {
            OrderId = request.OrderId,
            OrderDate = request.OrderDate,
            CustomerName = request.CustomerName,
            CustomerEmail = request.CustomerEmail,
            CustomerAddress = request.CustomerAddress,
            CustomerCity = request.CustomerCity,
            CustomerCountry = request.CustomerCountry,
            ShipName = request.ShipName,
            ShipAddress = request.ShipAddress,
            ShipCity = request.ShipCity,
            ShipCountry = request.ShipCountry,
            ShipperName = request.ShipperName,
            Items = request.Items ?? new List<InvoiceLineItem>()
        };

        // Fatura numarası üret: INV-2024-00123
        var invoiceNumber = $"INV-{DateTime.UtcNow:yyyy}-{request.OrderId:D5}";
        doc.InvoiceNumber = invoiceNumber;

        // QuestPDF ile PDF üret
        var pdfBytes = _pdfService.GenerateInvoicePdf(doc);

        // DB'ye kaydet (binary)
        var invoice = new Invoice
        {
            OrderId = request.OrderId,
            InvoiceNumber = invoiceNumber,
            CreatedAt = DateTime.UtcNow,
            PdfData = pdfBytes,
            TotalAmount = doc.Total,
        };

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Fatura oluşturuldu — {InvoiceNumber}, OrderId: {OrderId}, Tutar: {Total:C}",
            invoiceNumber, request.OrderId, doc.Total);

        // Event fırlat — şu an sadece log, ileride mail servisi buraya bağlanır
        await _eventHandler.HandleInvoiceCreatedAsync(new InvoiceCreatedEvent
        {
            InvoiceId = invoice.Id,
            OrderId = request.OrderId,
            InvoiceNumber = invoiceNumber,
            CustomerEmail = request.CustomerEmail,
            CustomerName = doc.CustomerName,
            TotalAmount = doc.Total,
            PdfData = pdfBytes,
            CreatedAt = invoice.CreatedAt,
        });

        return new InvoiceResponse
        {
            Success = true,
            InvoiceId = invoice.Id,
            InvoiceNumber = invoiceNumber,
            DownloadUrl = $"/api/invoice/{invoice.Id}/pdf"
        };
    }

    // ─── OrderId ile fatura bilgisi getir ──────────────────────────────────────
    public async Task<InvoiceResponse?> GetByOrderIdAsync(int orderId)
    {
        var invoice = await _db.Invoices.FirstOrDefaultAsync(i => i.OrderId == orderId);
        if (invoice == null) return null;

        return new InvoiceResponse
        {
            Success = true,
            InvoiceId = invoice.Id,
            InvoiceNumber = invoice.InvoiceNumber,
            DownloadUrl = $"/api/invoice/{invoice.Id}/pdf"
        };
    }

    // ─── PDF indir ────────────────────────────────────────────────────────────
    public async Task<(byte[] Data, string FileName)?> GetPdfAsync(int invoiceId)
    {
        var invoice = await _db.Invoices.FindAsync(invoiceId);
        if (invoice == null) return null;

        return (invoice.PdfData, $"{invoice.InvoiceNumber}.pdf");
    }

}
