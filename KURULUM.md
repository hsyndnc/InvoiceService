# Invoice Service Kurulum Kılavuzu (.NET / QuestPDF)

> **Dil:** C# / .NET 8  
> **Framework:** ASP.NET Core Web API  
> **PDF:** QuestPDF (community — ücretsiz)  
> **DB:** PostgreSQL + EF Core  
> **Port:** 7000

---

## Dosya Yapısı

```
invoice-service/
├── Controllers/
│   └── InvoiceController.cs      ← API endpoint'leri
├── Services/
│   ├── InvoiceService.cs         ← İş mantığı
│   └── PdfService.cs             ← QuestPDF ile PDF üretimi
├── Models/
│   └── InvoiceModels.cs          ← Request, Response, Document modelleri
├── Data/
│   └── NorthwindContext.cs       ← EF Core + Invoices tablosu
├── Events/
│   └── InvoiceEvents.cs          ← Mail servisi hook'u (şimdi boş)
├── order-service-entegrasyon.cs  ← order-service'e eklenecek kod
├── appsettings.json
├── Program.cs
└── InvoiceService.csproj
```

---

## Adım 1 — Projeyi Kur

```bash
cd invoice-service
dotnet restore
```

---

## Adım 2 — appsettings.json Güncelle

```json
{
  "ConnectionStrings": {
    "NorthwindDb": "Host=localhost;Port=5432;Database=northwind;Username=USER;Password=PASS"
  },
  "Urls": "http://localhost:7000"
}
```

---

## Adım 3 — Migration Oluştur ve Uygula

```bash
# Migration oluştur (sadece ilk kurulumda)
dotnet ef migrations add InitInvoices

# Migration uygula (uygulama başlarken otomatik da uygulanır)
dotnet ef database update
```

Bu adım Northwind DB'ye `Invoices` tablosu ekler:

```sql
CREATE TABLE "Invoices" (
    "Id"            SERIAL PRIMARY KEY,
    "OrderId"       INT NOT NULL UNIQUE,
    "InvoiceNumber" VARCHAR(50) NOT NULL UNIQUE,
    "CreatedAt"     TIMESTAMP DEFAULT NOW(),
    "PdfData"       BYTEA NOT NULL,       -- binary PDF
    "TotalAmount"   DECIMAL(18,2) NOT NULL
);
```

---

## Adım 4 — Servisi Başlat

```bash
dotnet run
# Swagger UI → http://localhost:7000/swagger
```

---

## Adım 5 — order-service'e Entegrasyon

`order-service-entegrasyon.cs` dosyasındaki kodu order-service'e ekle.

### order-service appsettings.json

```json
{
  "InvoiceServiceUrl": "http://localhost:7000"
}
```

### order-service Program.cs

```csharp
builder.Services.AddHttpClient("InvoiceService", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["InvoiceServiceUrl"]!);
    client.Timeout = TimeSpan.FromSeconds(10);
});
```

---

## Adım 6 — API Gateway'e Route Ekle (opsiyonel)

UI'dan fatura PDF'i indirmek istersen gateway'e route ekle:

```typescript
// api-gateway/src/index.ts
app.use(
  "/invoice",
  verifyToken,
  createProxyMiddleware({
    target: process.env.INVOICE_SERVICE_URL || "http://localhost:7000",
    changeOrigin: true,
    pathRewrite: { "^/invoice": "/api/invoice" },
  })
);
```

```env
# api-gateway/.env
INVOICE_SERVICE_URL=http://localhost:7000
```

---

## Endpoint'ler

### POST /api/invoice/generate
order-service tarafından çağrılır.

```json
// Request
{ "orderId": 10248 }

// Response (başarılı)
{
  "success": true,
  "invoiceId": 1,
  "invoiceNumber": "INV-2024-10248"
}

// Response (hata)
{
  "success": false,
  "error": "OrderId 99999 bulunamadı."
}
```

### GET /api/invoice/{id}/pdf
Fatura PDF'ini indirir.

```bash
# Örnek
curl http://localhost:7000/api/invoice/1/pdf --output fatura.pdf
```

---

## Akış

```
1. Kullanıcı sipariş verir
         ↓
2. order-service → DB'ye kaydeder → OrderId oluşur
         ↓
3. order-service → POST /api/invoice/generate { orderId: 10248 }
         ↓
4. invoice-service:
   - Northwind DB'den Orders + Customers + Order Details + Products + Shippers çeker
   - Fatura numarası üretir: INV-2024-10248
   - QuestPDF ile PDF üretir
   - PDF binary olarak DB'ye kaydeder
   - Event fırlatır (şu an sadece log)
         ↓
5. order-service'e { success: true, invoiceId: 1, invoiceNumber: "INV-2024-10248" } döner
         ↓
6. UI GET /invoice/1/pdf ile PDF'i indirebilir
```

---

## Mail Servisi Eklemek İstersen (İleride)

Sadece `Events/InvoiceEvents.cs` dosyasını aç:

```csharp
// Yeni handler yaz
public class MailInvoiceEventHandler : IInvoiceEventHandler
{
    public async Task HandleInvoiceCreatedAsync(InvoiceCreatedEvent evt)
    {
        // mail servisine HTTP çağrısı veya SMTP
        await _mailService.SendAsync(
            to: evt.CustomerEmail,
            subject: $"Faturanız Hazır — {evt.InvoiceNumber}",
            attachment: evt.PdfData
        );
    }
}
```

`Program.cs`'te tek satır değiştir:

```csharp
// ÖNCE
builder.Services.AddScoped<IInvoiceEventHandler, LoggingInvoiceEventHandler>();

// SONRA
builder.Services.AddScoped<IInvoiceEventHandler, MailInvoiceEventHandler>();
```

Başka hiçbir dosya değişmez.

---

## Tüm Servisler

```bash
cd auth-service       && npm run dev     # :4000
cd dashboard-service  && npm run dev     # :5000
cd ai-service         && python run.py   # :6000
cd api-gateway        && npm run dev     # :8080
cd invoice-service    && dotnet run      # :7000
cd dashboard-ui       && npm run dev     # :3000
```

---

## Port Özeti

| Servis | Port | Dışarıya açık? |
|---|---|---|
| auth-service | 4000 | Hayır |
| dashboard-service | 5000 | Hayır |
| ai-service | 6000 | Hayır |
| invoice-service | 7000 | Hayır |
| api-gateway | 8080 | Evet |
| dashboard-ui | 3000 | Evet |
