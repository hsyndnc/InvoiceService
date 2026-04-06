namespace InvoiceService.Models;

// order-service'ten gelecek istek
public class InvoiceRequest
{
    public int OrderId { get; set; }
    public DateTime OrderDate { get; set; }
    public string CustomerName { get; set; } = "";
    public string CustomerEmail { get; set; } = "";
    public string CustomerAddress { get; set; } = "";
    public string CustomerCity { get; set; } = "";
    public string CustomerCountry { get; set; } = "";
    public string ShipName { get; set; } = "";
    public string ShipAddress { get; set; } = "";
    public string ShipCity { get; set; } = "";
    public string ShipCountry { get; set; } = "";
    public string ShipperName { get; set; } = "";
    public List<InvoiceLineItem> Items { get; set; } = new();
}

// order-service'e dönecek yanıt
public class InvoiceResponse
{
    public bool Success { get; set; }
    public int? InvoiceId { get; set; }
    public string? InvoiceNumber { get; set; }
    public string? DownloadUrl { get; set; }
    public string? Error { get; set; }
}

// DB'den çekilen fatura verisi
public class InvoiceDocument
{
    public int OrderId { get; set; }
    public string InvoiceNumber { get; set; } = "";
    public DateTime OrderDate { get; set; }

    // Müşteri bilgileri
    public string CustomerName { get; set; } = "";
    public string CustomerEmail { get; set; } = "";
    public string CustomerAddress { get; set; } = "";
    public string CustomerCity { get; set; } = "";
    public string CustomerCountry { get; set; } = "";

    // Kargo bilgisi
    public string ShipName { get; set; } = "";
    public string ShipAddress { get; set; } = "";
    public string ShipCity { get; set; } = "";
    public string ShipCountry { get; set; } = "";
    public string ShipperName { get; set; } = "";

    // Ürün listesi
    public List<InvoiceLineItem> Items { get; set; } = new();

    // Hesaplanan alanlar
    public decimal Subtotal => Items.Sum(i => i.LineTotal);
    public decimal VatRate { get; set; } = 0.20m; // %20 KDV
    public decimal VatAmount => Subtotal * VatRate;
    public decimal Total => Subtotal + VatAmount;
}

public class InvoiceLineItem
{
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; }
    public decimal LineTotal => UnitPrice * Quantity * (1 - Discount);
}

// DB'de saklanacak fatura kaydı
public class Invoice
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string InvoiceNumber { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public byte[] PdfData { get; set; } = Array.Empty<byte>(); // binary PDF
    public decimal TotalAmount { get; set; }
}
