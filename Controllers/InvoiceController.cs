using Microsoft.AspNetCore.Mvc;
using InvoiceService.Models;

namespace InvoiceService.Controllers;

[ApiController]
[Route("api/invoice")]
public class InvoiceController : ControllerBase
{
    private readonly Services.InvoiceService _invoiceService;
    private readonly ILogger<InvoiceController> _logger;

    public InvoiceController(Services.InvoiceService invoiceService, ILogger<InvoiceController> logger)
    {
        _invoiceService = invoiceService;
        _logger = logger;
    }

    // ─── POST /api/invoice/generate ──────────────────────────────────────────
    // order-service bu endpoint'i çağırır
    // Body: { "orderId": 123 }
    [HttpPost("generate")]
    public async Task<ActionResult<InvoiceResponse>> Generate([FromBody] InvoiceRequest request)
    {
        _logger.LogInformation("Gelen request — OrderId: {OrderId}, OrderDate: {OrderDate}, CustomerEmail: {CustomerEmail}",
            request.OrderId, request.OrderDate, request.CustomerEmail);

        if (request.OrderId <= 0)
            return BadRequest(new InvoiceResponse { Success = false, Error = "Geçersiz OrderId." });

        var result = await _invoiceService.GenerateAsync(request);

        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }

    // ─── GET /api/invoice/{id}/pdf ────────────────────────────────────────────
    // dashboard-ui faturayı indirmek istediğinde kullanır
    [HttpGet("{id:int}/pdf")]
    public async Task<IActionResult> DownloadPdf(int id)
    {
        var result = await _invoiceService.GetPdfAsync(id);

        if (result == null)
            return NotFound(new { error = $"InvoiceId {id} bulunamadı." });

        var (data, fileName) = result.Value;
        return File(data, "application/pdf", fileName);
    }

    // ─── GET /api/invoice/by-order/{orderId} ──────────────────────────────────
    // Sipariş sayfasından fatura bilgisini sorgulamak için kullanılır
    [HttpGet("by-order/{orderId:int}")]
    public async Task<ActionResult<InvoiceResponse>> GetByOrderId(int orderId)
    {
        var result = await _invoiceService.GetByOrderIdAsync(orderId);

        if (result == null)
            return NotFound(new { error = $"OrderId {orderId} için fatura bulunamadı." });

        return Ok(result);
    }

    // ─── GET /api/invoice/health ─────────────────────────────────────────────
    [HttpGet("health")]
    public IActionResult Health() => Ok(new { status = "ok" });
}
