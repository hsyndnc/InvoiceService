using InvoiceService.Models;

namespace InvoiceService.Events;

// ─── Mail servisi ileride buraya bağlanacak ──────────────────────────────────
// Şimdilik boş implementasyon var.
// İleride mail servisi ekleyince sadece MailNotificationHandler'ı doldurursun,
// başka hiçbir dosya değişmez.

public class InvoiceCreatedEvent
{
    public int InvoiceId { get; set; }
    public int OrderId { get; set; }
    public string InvoiceNumber { get; set; } = "";
    public string CustomerEmail { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public decimal TotalAmount { get; set; }
    public byte[] PdfData { get; set; } = Array.Empty<byte>();
    public DateTime CreatedAt { get; set; }
}

// Handler interface — ileride farklı handler'lar eklenebilir
public interface IInvoiceEventHandler
{
    Task HandleInvoiceCreatedAsync(InvoiceCreatedEvent evt);
}

// ─── Şu an: sadece log ───────────────────────────────────────────────────────
public class LoggingInvoiceEventHandler : IInvoiceEventHandler
{
    private readonly ILogger<LoggingInvoiceEventHandler> _logger;

    public LoggingInvoiceEventHandler(ILogger<LoggingInvoiceEventHandler> logger)
    {
        _logger = logger;
    }

    public Task HandleInvoiceCreatedAsync(InvoiceCreatedEvent evt)
    {
        _logger.LogInformation(
            "Fatura oluşturuldu — InvoiceId: {InvoiceId}, OrderId: {OrderId}, " +
            "InvoiceNumber: {InvoiceNumber}, Tutar: {Total:C}",
            evt.InvoiceId, evt.OrderId, evt.InvoiceNumber, evt.TotalAmount
        );

        // TODO: Mail servisi eklenince burası dolacak
        // await _mailService.SendInvoiceEmailAsync(evt.CustomerEmail, evt.PdfData);

        return Task.CompletedTask;
    }
}

// ─── n8n Webhook Handler — fatura oluşturulduğunda n8n'e bildirim gönderir ───
public class N8nWebhookInvoiceEventHandler : IInvoiceEventHandler
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<N8nWebhookInvoiceEventHandler> _logger;

    public N8nWebhookInvoiceEventHandler(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<N8nWebhookInvoiceEventHandler> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task HandleInvoiceCreatedAsync(InvoiceCreatedEvent evt)
    {
        _logger.LogInformation(
            "Fatura oluşturuldu — InvoiceId: {InvoiceId}, OrderId: {OrderId}, " +
            "InvoiceNumber: {InvoiceNumber}, Tutar: {Total:C}",
            evt.InvoiceId, evt.OrderId, evt.InvoiceNumber, evt.TotalAmount);

        var webhookUrl = _configuration["N8nWebhookUrl"];
        if (string.IsNullOrEmpty(webhookUrl))
        {
            _logger.LogWarning("N8nWebhookUrl ayarlanmamış, webhook gönderilmedi.");
            return;
        }

        _logger.LogInformation("n8n webhook gönderiliyor — Email: '{Email}', WebhookUrl: {Url}",
            evt.CustomerEmail, webhookUrl);

        var payload = new
        {
            invoiceId = evt.InvoiceId,
            orderId = evt.OrderId,
            invoiceNumber = evt.InvoiceNumber,
            customerEmail = evt.CustomerEmail,
            customerName = evt.CustomerName,
            totalAmount = evt.TotalAmount,
            createdAt = evt.CreatedAt,
            pdfBase64 = Convert.ToBase64String(evt.PdfData)
        };

        try
        {
            var client = _httpClientFactory.CreateClient();
            var response = await client.PostAsJsonAsync(webhookUrl, payload);

            if (response.IsSuccessStatusCode)
                _logger.LogInformation("n8n webhook başarıyla gönderildi — InvoiceId: {InvoiceId}", evt.InvoiceId);
            else
                _logger.LogWarning("n8n webhook başarısız — StatusCode: {StatusCode}", response.StatusCode);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "n8n webhook gönderilirken hata oluştu — InvoiceId: {InvoiceId}", evt.InvoiceId);
        }
    }
}
