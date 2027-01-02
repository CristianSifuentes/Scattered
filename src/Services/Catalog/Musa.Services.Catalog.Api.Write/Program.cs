using Microsoft.EntityFrameworkCore;
using Musa.Services.Catalog;
using Musa.Services.Catalog.Data;
using Musa.Shared.Communication.Outbox;

// Catalog (paso 4, D22): el contexto de Musa que reemplazará a Products. Nace al lado (expandir): Products sigue vivo.
WebApplication app = DefaultMusaWebApplication.Create(args, builder =>
{
    builder.Services.AddSqlServer<CatalogDb>("musa_catalog", "sqlserver-catalog");
    builder.Services.AddHealthChecks().AddCheck<BaseDelCatalogo>("musa_catalog");
    // Paso 4.2: los eventos salen por el outbox de musa_catalog hacia el exchange musa.catalog.
    builder.Services.AddScoped<IOutboxStore>(sp => sp.GetRequiredService<CatalogDb>());
    builder.Services.AddOutboxRelay<IntegrationMessage>();
    builder.Services.AddServiceBusIntegrationPublisher(builder.Configuration);
    builder.Services.AddHostedService<RelevoDeFichas>();   // D57: las fichas para Catalog.Api.Read
    // Paso 4.3: reservas de stock (solo de servicio a servicio) y su barrido de vencidas.
    builder.Services.Configure<ReservasOptions>(builder.Configuration.GetSection("Catalog:Reservations"));
    builder.Services.AddScoped<ServicioDeReservas>();
    builder.Services.AddHostedService<BarridoDeReservas>();
    // Paso 6.4: Catalog escucha a Sales (confirmar y liberar reservas), con inbox en musa_catalog.
    builder.Services.AddHandlersInAssembly<EventosDeVentas>();
    builder.Services.AddServiceBusIntegrationConsumer(builder.Configuration);
    builder.Services.AddSqlServerInbox<CatalogDb>();
});

// Lectura (anexo de contratos, rutas por contexto).
app.MapGet("/api/catalog/products", async (bool? includeInactive, CatalogDb db) =>   // sin el parámetro, solo activos: como siempre (D28)
    await db.Products.AsNoTracking().Where(p => p.IsActive || includeInactive == true).OrderBy(p => p.ProductId).ToListAsync());

app.MapGet("/api/catalog/products/{id:int}", async (int id, CatalogDb db) =>
    await db.Products.AsNoTracking().SingleOrDefaultAsync(p => p.ProductId == id) is { } producto
        ? Results.Ok(producto)
        : Results.Problem(statusCode: 404, title: $"No existe el producto {id}"));

// D33: los últimos ajustes manuales de un producto, con su motivo. Lo que mueven los pedidos no está aquí.
app.MapGet("/api/catalog/products/{id:int}/stock-adjustments", async (int id, CatalogDb db) =>
    await db.Products.AnyAsync(p => p.ProductId == id)
        ? Results.Ok(await db.StockAdjustments.AsNoTracking().Where(a => a.ProductId == id).OrderByDescending(a => a.StockAdjustmentId).Take(50)
            .Select(a => new { a.StockAdjustmentId, a.Delta, a.OldStock, a.NewStock, a.Reason, CreatedUtc = DateTime.SpecifyKind(a.CreatedUtc, DateTimeKind.Utc) }).ToListAsync())
        : Results.Problem(statusCode: 404, title: $"No existe el producto {id}"));

app.MapGet("/api/catalog/categories", async (CatalogDb db) =>
    await db.Categories.AsNoTracking().OrderBy(c => c.CategoryId).ToListAsync());

app.MapEscrituras();
app.MapReservas();
app.MapFichas();

DefaultMusaWebApplication.Run(app);
