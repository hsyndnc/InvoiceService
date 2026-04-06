using Microsoft.EntityFrameworkCore;
using InvoiceService.Data;
using InvoiceService.Events;
using InvoiceService.Services;

var builder = WebApplication.CreateBuilder(args);

// ─── Servisler ────────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// PostgreSQL — Fatura Veritabanı
builder.Services.AddDbContext<NorthwindContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("InvoiceServiceDb")));

// PDF üretici
builder.Services.AddScoped<PdfService>();

// Fatura iş mantığı
builder.Services.AddScoped<InvoiceService.Services.InvoiceService>();

// Event handler — fatura oluşturulduğunda n8n webhook'a bildirim gönderir
builder.Services.AddScoped<IInvoiceEventHandler, N8nWebhookInvoiceEventHandler>();

// HttpClient — order-service çağrıları için (ileride gerekirse)
builder.Services.AddHttpClient();

var app = builder.Build();

// ─── Middleware ───────────────────────────────────────────────────────────────
app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

// ─── Migration otomatik uygula ────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<NorthwindContext>();
    db.Database.Migrate();
}

app.Run();
