using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Musa.Services.Sales;
using MongoDB.Bson.Serialization;
using Musa.Services.Sales.Copias;
using Musa.Services.Sales.Domain;
using Musa.Shared.Communication.Outbox;

// Sales (paso 6, D23): nace al lado de Orders (expandir), sobre musa_sales. 6.1: las copias locales (D4) y su consumer,
// dentro del mismo proceso (memoria del Mac), con inbox en musa_sales (D6).
WebApplication app = DefaultMusaWebApplication.Create(args, builder =>
{
    builder.Services.AddSqlServer<SalesDb>("musa_sales", "sqlserver-sales");
    builder.Services.AddHealthChecks().AddCheck<BaseDeVentas>("musa_sales");
    builder.Services.AddHandlersInAssembly<CopiaDeProductos>();
    builder.Services.AddServiceBusIntegrationConsumer(builder.Configuration);
    builder.Services.AddSqlServerInbox<SalesDb>();

    // 6.2: el pedido con event sourcing (D7) en SU colección (EventsSales, D23), el outbox dentro de los eventos (D21)
    // publicado en musa.sales, la reserva en Catalog (D5) y la proyección a musa_sales.
    RegistrarEventos();
    builder.Services.AddMusaMongoDbConnectionProvider(builder.Configuration);
    builder.Services.AddEventSourcing(builder.Configuration);
    builder.Services.AddSingleton<IOutboxStore, MongoEventStoreOutbox>();
    builder.Services.AddServiceBusIntegrationPublisher(builder.Configuration);
    builder.Services.AddOutboxRelay<IntegrationMessage>();
    builder.Services.AddHttpClient("catalog");
    builder.Services.AddScoped<ClienteDeCatalogo>();
    builder.Services.AddScoped<ServicioDePedidos>();
    builder.Services.AddScoped<CambiosDeEstado>();
});

// Lectura de las copias: para operar y para las pruebas (qué sabe Sales de los demás).
app.MapGet("/api/sales/copies", async (SalesDb db) => new
{
    Customers = await db.Customers.CountAsync(), Branches = await db.Branches.CountAsync(),
    Employees = await db.Employees.CountAsync(), Products = await db.Products.CountAsync()
});
app.MapGet("/api/sales/copies/customers/{id:int}", async (int id, SalesDb db) =>
    await db.Customers.FindAsync(id) is { } c ? Results.Ok(c) : Results.NotFound());
app.MapGet("/api/sales/copies/products/{id:int}", async (int id, SalesDb db) =>
    await db.Products.FindAsync(id) is { } p ? Results.Ok(p) : Results.NotFound());

app.MapPedidos();

DefaultMusaWebApplication.Run(app);

static void RegistrarEventos()
{
    BsonClassMap.RegisterClassMap<OrderCreated>();
    BsonClassMap.RegisterClassMap<OrderPaid>();
    BsonClassMap.RegisterClassMap<OrderDispatched>();
    BsonClassMap.RegisterClassMap<OrderCompleted>();
    BsonClassMap.RegisterClassMap<OrderCancelled>();
    BsonClassMap.RegisterClassMap<OrderFailed>();
}
