using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Musa.Services.Sales.Domain;
using Musa.Shared.Communication.Outbox;
using Musa.Shared.EventSourcing;
using Contrato = Musa.Contracts.Sales;

namespace Musa.Services.Sales;

/// <summary>Una fila de la lista de pedidos: sin líneas, notas ni dirección, que están en el detalle.</summary>
public record PedidoResumen(int OrderId, int CustomerId, int? BranchId, int? EmployeeId, DateTime OrderDate, string Status, decimal Total,
    string? TrackingNumber);

public record PedidoRespuesta(int OrderId, int CustomerId, int? BranchId, int? EmployeeId, DateTime OrderDate, string Status,
    decimal Total, string? Notes, Entrega? Delivery, List<Linea> Lines, string? TrackingNumber, string? Reason = null)
{
    public static PedidoRespuesta De(Order o) => new(o.OrderId, o.CustomerId, o.BranchId, o.EmployeeId, o.OrderDate, o.Status,
        o.Total, o.Notes, o.Delivery, o.Lines, o.TrackingNumber, o.Reason);
}

/// <summary>
/// La reserva de stock en Catalog (D5): la ÚNICA llamada síncrona del sistema. Topes de la estación 6 (sección 2): 2 s por
/// intento y 2 reintentos con espera creciente. Reservar es idempotente por OrderId en Catalog, así que reintentar es seguro.
/// </summary>
public class ClienteDeCatalogo(IHttpClientFactory http, IServiceDiscovery discovery, ILogger<ClienteDeCatalogo> logger)
{
    public static readonly TimeSpan PorIntento = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan[] Esperas = [TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2)];

    public record LineaReservada(int ProductId, int Quantity, decimal UnitPrice);
    public record Resultado(HttpStatusCode Estado, List<LineaReservada>? Lineas = null, string? Detalle = null);

    public async Task<Resultado> Reservar(int orderId, IEnumerable<LineaPedida> lineas, CancellationToken ct)
    {
        string catalogo = await discovery.GetFullAddress(DiscoveryServices.Microservices.Catalog, ct);
        var cuerpo = new { orderId, lines = lineas.Select(l => new { productId = l.ProductId, quantity = l.Quantity }) };
        for (int intento = 0; ; intento++)
        {
            try
            {
                using var tope = CancellationTokenSource.CreateLinkedTokenSource(ct);
                tope.CancelAfter(PorIntento);
                using HttpResponseMessage r = await http.CreateClient("catalog").PostAsJsonAsync($"{catalogo}/api/catalog/reservations", cuerpo, tope.Token);
                if (r.IsSuccessStatusCode)
                {
                    JsonElement d = await r.Content.ReadFromJsonAsync<JsonElement>(ct);
                    return new Resultado(HttpStatusCode.Created, d.GetProperty("lines").EnumerateArray()
                        .Select(l => new LineaReservada(l.GetProperty("productId").GetInt32(), l.GetProperty("quantity").GetInt32(),
                            l.GetProperty("unitPrice").GetDecimal())).ToList());
                }
                if (r.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.BadRequest)
                    return new Resultado(r.StatusCode, Detalle: await Titulo(r, ct));
                logger.LogWarning("Catalog respondió {Estado} al reservar el pedido {OrderId}", r.StatusCode, orderId);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
            {
                logger.LogWarning("Catalog no respondió al reservar el pedido {OrderId} (intento {Intento}): {Error}", orderId, intento + 1, ex.Message);
            }
            if (intento == Esperas.Length)
            {
                // D27 (R-reserva-liberada-al-rendirse): sin respuesta o con 5xx no sabemos si Catalog reservó. Si lo hizo tarde,
                // esas unidades quedarían retenidas 15 minutos sin poder venderse; se pide liberarlas antes de responder.
                // Si la liberación también falla, la reserva vence sola, como antes.
                await Liberar(orderId);
                return new Resultado(HttpStatusCode.ServiceUnavailable, Detalle: "Catalog no respondió a la reserva.");
            }
            await Task.Delay(Esperas[intento], ct);
        }
    }

    /// <summary>Compensación de la saga: libera lo reservado. Si falla, la reserva vence sola a los 15 minutos.</summary>
    public async Task Liberar(int orderId)
    {
        try
        {
            using var tope = new CancellationTokenSource(PorIntento);
            string catalogo = await discovery.GetFullAddress(DiscoveryServices.Microservices.Catalog, tope.Token);
            await http.CreateClient("catalog").DeleteAsync($"{catalogo}/api/catalog/reservations/{orderId}", tope.Token);
        }
        catch (Exception ex)
        {
            logger.LogWarning("No se pudo liberar la reserva del pedido {OrderId}; vencerá sola: {Error}", orderId, ex.Message);
        }
    }

    private static async Task<string?> Titulo(HttpResponseMessage r, CancellationToken ct)
    {
        try { return (await r.Content.ReadFromJsonAsync<JsonElement>(ct)).GetProperty("title").GetString(); }
        catch { return null; }
    }
}

/// <summary>
/// Por qué no se creó un pedido, en «code» del ProblemDetails (D38). El mismo 409 quería decir «sin stock» o «en curso», y
/// solo el texto los distinguía. Es un campo añadido: quien no lo lee sigue igual.
/// </summary>
public static class CodigosDeError
{
    public const string EnCurso = "in_progress", SinStock = "out_of_stock", NoConocido = "unknown_reference", Inactivo = "inactive_reference";
}

/// <summary>
/// Crear un pedido (paso 6.2): la saga orquestada por Sales (D5).
///   1. Idempotency-Key: la misma clave en 24 h devuelve el mismo pedido.
///   2. Reglas del dominio (400) y copias locales (404 lo que no conoce).
///   3. OrderId de la secuencia (D8) y la clave anotada ANTES de reservar.
///   4. Reserva en Catalog (409 sin stock: no reserva nada).
///   5. El pedido y su OrderCreated de integración, en una sola escritura del event store (D21).
/// Si algo falla después de reservar, compensa: libera la reserva y olvida la clave.
/// </summary>
public class ServicioDePedidos(SalesDb db, IAggregateRepository<Order> pedidos, ClienteDeCatalogo catalogo, ISerializer serializer)
{
    public async Task<IResult> Crear(string? clave, NuevoPedido p, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(clave) || clave.Length > 100)
            return Results.ValidationProblem(new Dictionary<string, string[]>
                { ["Idempotency-Key"] = ["La cabecera Idempotency-Key es obligatoria (hasta 100 caracteres)."] });

        ClaveDeIdempotencia? vista = await db.IdempotencyKeys.FindAsync([clave], ct);
        if (vista is not null)
        {
            if (ReglasDePedido.ClaveVigente(vista.CreatedUtc, DateTime.UtcNow))
                return await pedidos.GetByIdOrDefaultAsync(IdDePedido.AGuid(vista.OrderId), ct) is { } existente
                    ? Results.Ok(PedidoRespuesta.De(existente))
                    : EnCurso();
            db.IdempotencyKeys.Remove(vista);   // venció: la clave crea un pedido nuevo
            await db.SaveChangesAsync(ct);
        }

        var errores = ReglasDePedido.Validar(p);
        if (errores.Count > 0) return Results.ValidationProblem(errores);
        if (await RevisarCopias(p, ct) is { } problema) return problema;

        int orderId = await Siguiente("OrderId_Sequence", ct);
        db.IdempotencyKeys.Add(new ClaveDeIdempotencia { IdempotencyKey = clave, OrderId = orderId, CreatedUtc = DateTime.UtcNow });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2627 or 2601 })
        {
            return EnCurso();
        }

        // SAGA, paso 1: aquí Sales le pide a Catalog que aparte el stock (llamada HTTP)
        ClienteDeCatalogo.Resultado reserva = await catalogo.Reservar(orderId, p.Lines, ct);
        if (reserva.Lineas is null)
        {
            // SAGA: no se pudo apartar; aquí termina y no se crea ningún pedido
            await Olvidar(clave);
            return Error((int)reserva.Estado, reserva.Detalle ?? "No se pudo reservar el stock.",
                reserva.Estado == HttpStatusCode.Conflict ? CodigosDeError.SinStock : null);
        }

        try
        {
            var precios = reserva.Lineas.ToDictionary(l => l.ProductId, l => l.UnitPrice);   // la foto del precio del día
            var lineas = new List<Linea>();
            foreach (LineaPedida l in p.Lines)
                lineas.Add(new Linea(await Siguiente("OrderLineId_Sequence", ct), l.ProductId, l.Quantity, precios[l.ProductId]));
            Order pedido = Order.Crear(orderId, p, lineas, DateTime.UtcNow);
            // SAGA, paso 2: aquí guarda el pedido en MongoDB, junto con el aviso OrderCreated que después sale por RabbitMQ
            await pedidos.SaveAsync(pedido, Integracion(pedido).ToEventStoreEntry(), ct);
            return Results.Created($"/api/sales/orders/{orderId}", PedidoRespuesta.De(pedido));
        }
        catch
        {
            // SAGA, compensación: algo falló después de apartar; aquí le pide a Catalog que devuelva el stock
            await catalogo.Liberar(orderId);   // compensación (D5)
            await Olvidar(clave);              // olvida la clave para que se pueda volver a intentar
            throw;
        }
    }

    public OutboxMessage Integracion(Order o) => OutboxMessage.Integration(new Contrato.OrderCreated(o.OrderId, o.CustomerId,
            o.BranchId, o.EmployeeId, o.OrderDate, o.Status, o.Total, o.Notes,
            o.Delivery is { } d ? new Contrato.DeliveryAddress(d.Street, d.City, d.Country) : null,
            o.Lines.Select(l => new Contrato.OrderLine(l.OrderLineId, l.ProductId, l.Quantity, l.UnitPrice)).ToList()),
        Clave<Contrato.OrderCreated>(), serializer);

    private static IResult EnCurso() =>
        Error(409, "Un pedido con esta Idempotency-Key está en curso; reintenta en unos segundos.", CodigosDeError.EnCurso);

    private static IResult Error(int estado, string titulo, string? codigo) => Results.Problem(statusCode: estado, title: titulo,
        extensions: codigo is null ? null : new Dictionary<string, object?> { ["code"] = codigo });

    public static string Clave<T>() => $"{typeof(T).Name}.v{ContractVersionAttribute.Of(typeof(T))}";

    /// <summary>Lo que Sales no conoce (copias locales, D4) es 404; lo que conoce pero está inactivo, 400.</summary>
    private async Task<IResult?> RevisarCopias(NuevoPedido p, CancellationToken ct)
    {
        var faltan = new List<string>();
        var inactivos = new List<string>();
        void Revisar(string que, int id, bool? activo)
        {
            if (activo is null) faltan.Add($"{que} {id}");
            else if (activo == false) inactivos.Add($"{que} {id}");
        }
        Revisar("cliente", p.CustomerId, (await db.Customers.FindAsync([p.CustomerId], ct))?.IsActive);
        if (p.BranchId is int b) Revisar("sucursal", b, (await db.Branches.FindAsync([b], ct))?.IsActive);
        if (p.EmployeeId is int e) Revisar("empleado", e, (await db.Employees.FindAsync([e], ct))?.IsActive);
        var ids = p.Lines.Select(l => l.ProductId).ToList();
        var productos = await db.Products.AsNoTracking().Where(x => ids.Contains(x.ProductId)).ToDictionaryAsync(x => x.ProductId, ct);
        foreach (int id in ids) Revisar("producto", id, productos.TryGetValue(id, out var x) ? x.IsActive : null);
        if (faltan.Count > 0) return Error(404, $"Sales no conoce: {string.Join(", ", faltan)}.", CodigosDeError.NoConocido);
        if (inactivos.Count > 0) return Error(400, $"Inactivo: {string.Join(", ", inactivos)}.", CodigosDeError.Inactivo);
        return null;
    }

    /// <summary>
    /// D8: los IDs de Sales salen de sus dos secuencias (OrderId desde 201, OrderLineId desde 598). Comando directo: SQL Server
    /// no admite NEXT VALUE FOR dentro de la subconsulta con la que EF compone un SqlQuery.
    /// </summary>
    private async Task<int> Siguiente(string secuencia, CancellationToken ct)
    {
        string sql = secuencia switch
        {
            "OrderId_Sequence" => "SELECT NEXT VALUE FOR dbo.OrderId_Sequence",
            "OrderLineId_Sequence" => "SELECT NEXT VALUE FOR dbo.OrderLineId_Sequence",
            _ => throw new ArgumentOutOfRangeException(nameof(secuencia))
        };
        System.Data.Common.DbConnection conexion = db.Database.GetDbConnection();
        if (conexion.State != System.Data.ConnectionState.Open) await db.Database.OpenConnectionAsync(ct);
        await using System.Data.Common.DbCommand comando = conexion.CreateCommand();
        comando.CommandText = sql;
        return Convert.ToInt32(await comando.ExecuteScalarAsync(ct));
    }

    private Task Olvidar(string clave) =>
        db.IdempotencyKeys.Where(k => k.IdempotencyKey == clave).ExecuteDeleteAsync(CancellationToken.None);
}

/// <summary>
/// La proyección relacional (D7): de los eventos de integración de Sales a dbo.Orders y dbo.OrderLines, con las columnas
/// de SQLDeep. La verdad es el event store; esto se deriva. Idempotente: si la fila ya está, no hace nada.
/// </summary>
public class ProyeccionDePedidos(IServiceScopeFactory scopes) : IIntegrationMessageHandler<Contrato.OrderCreated>
{
    public async Task Handle(IntegrationMessage<Contrato.OrderCreated> m, CancellationToken ct = default)
    {
        Contrato.OrderCreated o = m.Content;
        using IServiceScope scope = scopes.CreateScope();
        SalesDb db = scope.ServiceProvider.GetRequiredService<SalesDb>();
        if (await db.Orders.AnyAsync(x => x.OrderId == o.OrderId, ct)) return;
        db.Orders.Add(new PedidoFila
        {
            OrderId = o.OrderId, CustomerId = o.CustomerId, BranchId = o.BranchId, EmployeeId = o.EmployeeId, OrderDate = o.OrderDate,
            Status = o.Status, Total = o.Total, Notes = o.Notes, DeliveryStreet = o.Delivery?.Street, DeliveryCity = o.Delivery?.City,
            DeliveryCountry = o.Delivery?.Country
        });
        db.OrderLines.AddRange(o.Lines.Select(l => new LineaFila
            { OrderLineId = l.OrderLineId, OrderId = o.OrderId, ProductId = l.ProductId, Quantity = l.Quantity, UnitPrice = l.UnitPrice }));
        await db.SaveChangesAsync(ct);
    }
}

public record Despacho(string? TrackingNumber);
public record Cancelacion(string? Reason);

/// <summary>
/// Los cambios de estado (paso 6.3). Cada uno: lee el pedido de su event store, aplica la transición del dominio (409 si no
/// vale) y guarda el evento con su mensaje de integración en una sola escritura (D21). Dos cambios a la vez sobre el mismo
/// pedido: el event store rechaza la versión repetida y el segundo recibe 409.
/// </summary>
public class CambiosDeEstado(IAggregateRepository<Order> pedidos, ISerializer serializer)
{
    public Task<IResult> Pagar(int id, CancellationToken ct) =>
        Cambiar(id, (o, t) => o.Pagar(t), (o, t) => new Contrato.OrderPaid(o.OrderId, t), ct);

    public Task<IResult> Despachar(int id, Despacho d, CancellationToken ct) =>
        Cambiar(id, (o, t) => o.Despachar(d.TrackingNumber, t), (o, t) => new Contrato.OrderDispatched(o.OrderId, t, o.TrackingNumber!), ct);

    public Task<IResult> Completar(int id, CancellationToken ct) =>
        Cambiar(id, (o, t) => o.Completar(t), (o, t) => new Contrato.OrderCompleted(o.OrderId, t), ct);

    // SAGA, cancelar: aquí se cancela el pedido. Sales guarda OrderCancelled y Catalog, al recibir el aviso, devuelve el stock
    public Task<IResult> Cancelar(int id, Cancelacion c, CancellationToken ct) =>
        Cambiar(id, (o, t) => o.Cancelar(c.Reason, t), (o, t) => new Contrato.OrderCancelled(o.OrderId, t, o.Reason!), ct);

    private async Task<IResult> Cambiar<T>(int id, Func<Order, DateTime, (int Estado, string Error)?> transicion,
        Func<Order, DateTime, T> integracion, CancellationToken ct) where T : notnull
    {
        // 1. Cargar: lee los eventos y reconstruye el pedido
        if (await pedidos.GetByIdOrDefaultAsync(IdDePedido.AGuid(id), ct) is not { } pedido)
            return Results.Problem(statusCode: 404, title: $"No existe el pedido {id}");
        DateTime ahora = DateTime.UtcNow;
        // 2. Aplicar: aquí paga, despacha, completa o cancela; si el estado no lo permite, responde 409
        if (transicion(pedido, ahora) is { } error) return Results.Problem(statusCode: error.Estado, title: error.Error);
        try
        {
            // 3. Guardar: aquí guarda el evento nuevo (por ejemplo, OrderCancelled) junto con su aviso para RabbitMQ
            await pedidos.SaveAsync(pedido, OutboxMessage.Integration(integracion(pedido, ahora), ServicioDePedidos.Clave<T>(), serializer).ToEventStoreEntry(), ct);
        }
        catch (Exception ex) when (ex is System.Data.DBConcurrencyException || ex.GetType().Name == "MongoWriteException")
        {
            return Results.Problem(statusCode: 409, title: $"El pedido {id} cambió a la vez por otro lado; vuelve a leerlo.");
        }
        return Results.Ok(PedidoRespuesta.De(pedido));
    }
}

/// <summary>La proyección de los cambios de estado (6.3): Status y, al despachar, el número de guía.</summary>
public class ProyeccionDeEstados(IServiceScopeFactory scopes) :
    IIntegrationMessageHandler<Contrato.OrderPaid>, IIntegrationMessageHandler<Contrato.OrderDispatched>,
    IIntegrationMessageHandler<Contrato.OrderCompleted>, IIntegrationMessageHandler<Contrato.OrderCancelled>,
    IIntegrationMessageHandler<Contrato.OrderFailed>
{
    public Task Handle(IntegrationMessage<Contrato.OrderPaid> m, CancellationToken ct = default) => Poner(m.Content.OrderId, Estado.Paid, null, ct);
    public Task Handle(IntegrationMessage<Contrato.OrderDispatched> m, CancellationToken ct = default) =>
        Poner(m.Content.OrderId, Estado.Dispatched, m.Content.TrackingNumber, ct);
    public Task Handle(IntegrationMessage<Contrato.OrderCompleted> m, CancellationToken ct = default) => Poner(m.Content.OrderId, Estado.Completed, null, ct);
    public Task Handle(IntegrationMessage<Contrato.OrderCancelled> m, CancellationToken ct = default) => Poner(m.Content.OrderId, Estado.Cancelled, null, ct);
    public Task Handle(IntegrationMessage<Contrato.OrderFailed> m, CancellationToken ct = default) => Poner(m.Content.OrderId, Estado.Failed, null, ct);

    /// <summary>Si la fila aún no existe (su OrderCreated no llegó), es un error visible: reintentos y cola de muertos.</summary>
    private async Task Poner(int orderId, string estado, string? guia, CancellationToken ct)
    {
        using IServiceScope scope = scopes.CreateScope();
        SalesDb db = scope.ServiceProvider.GetRequiredService<SalesDb>();
        PedidoFila fila = await db.Orders.FindAsync([orderId], ct)
                          ?? throw new InvalidOperationException($"La proyección no tiene el pedido {orderId}: falta su OrderCreated");
        fila.Status = estado;
        if (guia is not null) fila.TrackingNumber = guia;
        await db.SaveChangesAsync(ct);
    }
}

/// <summary>
/// ReservationLost (paso 6.4): la reserva venció antes de confirmarse y Catalog ya no tiene stock para rehacerla. El pedido
/// pasa a Failed (y su OrderFailed hace que Catalog libere lo que quede). Si el pedido ya está en un estado final, no hace
/// nada; si avanzó más allá de Created, es un caso que decide una persona: error visible (cola de muertos).
/// </summary>
public class PerdidaDeReserva(IServiceScopeFactory scopes) : IIntegrationMessageHandler<Musa.Contracts.Catalog.ReservationLost>
{
    public async Task Handle(IntegrationMessage<Musa.Contracts.Catalog.ReservationLost> m, CancellationToken ct = default)
    {
        using IServiceScope scope = scopes.CreateScope();
        var pedidos = scope.ServiceProvider.GetRequiredService<IAggregateRepository<Order>>();
        var serializer = scope.ServiceProvider.GetRequiredService<ISerializer>();
        Order pedido = await pedidos.GetByIdOrDefaultAsync(IdDePedido.AGuid(m.Content.OrderId), ct)
                       ?? throw new InvalidOperationException($"ReservationLost de un pedido que Sales no tiene: {m.Content.OrderId}");
        if (pedido.Status is Estado.Failed or Estado.Cancelled) return;
        DateTime ahora = DateTime.UtcNow;
        const string motivo = "La reserva venció antes de confirmarse y ya no había stock";
        if (pedido.Fallar(motivo, ahora) is { } error)
            throw new InvalidOperationException($"ReservationLost: {error.Error} Lo decide una persona.");
        await pedidos.SaveAsync(pedido, OutboxMessage.Integration(new Contrato.OrderFailed(pedido.OrderId, ahora, motivo),
            ServicioDePedidos.Clave<Contrato.OrderFailed>(), serializer).ToEventStoreEntry(), ct);
    }
}

public static class PedidosEndpoints
{
    public static void MapPedidos(this WebApplication app)
    {
        // La clave se declara como parámetro de cabecera para que Swagger la muestre y se pueda probar desde ahí; el
        // comportamiento es el de antes: sin clave, 400.
        app.MapPost("/api/sales/orders", ([Microsoft.AspNetCore.Mvc.FromHeader(Name = "Idempotency-Key")] string? clave, NuevoPedido pedido,
                ServicioDePedidos servicio, CancellationToken ct) => servicio.Crear(clave, pedido, ct));

        app.MapPost("/api/sales/orders/{id:int}/pay", (int id, CambiosDeEstado c, CancellationToken ct) => c.Pagar(id, ct));
        app.MapPost("/api/sales/orders/{id:int}/dispatch", (int id, Despacho d, CambiosDeEstado c, CancellationToken ct) => c.Despachar(id, d, ct));
        app.MapPost("/api/sales/orders/{id:int}/complete", (int id, CambiosDeEstado c, CancellationToken ct) => c.Completar(id, ct));
        app.MapPost("/api/sales/orders/{id:int}/cancel", (int id, Cancelacion? body, CambiosDeEstado c, CancellationToken ct) =>
            c.Cancelar(id, body ?? new Cancelacion(null), ct));

        // D30: la lista sale de la proyección (dbo.Orders), que puede ir unos segundos detrás; el detalle, del event store.
        app.MapGet("/api/sales/orders", async (int? page, int? pageSize, string? status, int? customerId, int? branchId, DateOnly? from,
            DateOnly? to, int[] productId, SalesDb db, CancellationToken ct) =>
        {
            Paginado pagina = Paginado.De(page, pageSize);
            var errores = pagina.Validar();
            foreach (var (campo, mensajes) in new FiltroDePedidos(status, from, to).Validar()) errores[campo] = mensajes;
            if (errores.Count > 0) return Results.ValidationProblem(errores);

            IQueryable<PedidoFila> q = db.Orders.AsNoTracking();
            if (status is not null) q = q.Where(o => o.Status == status);
            if (customerId is not null) q = q.Where(o => o.CustomerId == customerId);
            if (branchId is not null) q = q.Where(o => o.BranchId == branchId);
            if (from is { } desde) { DateTime inicio = desde.ToDateTime(TimeOnly.MinValue); q = q.Where(o => o.OrderDate >= inicio); }
            if (to is { } hasta) { DateTime fin = hasta.ToDateTime(TimeOnly.MaxValue); q = q.Where(o => o.OrderDate <= fin); }
            // Con varios productos, basta con que el pedido lleve uno. Es un EXISTS: el pedido sale una vez aunque lleve dos.
            if (productId.Length > 0) q = q.Where(o => db.OrderLines.Any(l => l.OrderId == o.OrderId && productId.Contains(l.ProductId)));
            int total = await q.CountAsync(ct);
            // El id desempata: sin él, dos pedidos del mismo segundo podrían repetirse o faltar entre páginas.
            var filas = await q.OrderByDescending(o => o.OrderDate).ThenByDescending(o => o.OrderId).Skip(pagina.Saltar).Take(pagina.PageSize)
                .Select(o => new PedidoResumen(o.OrderId, o.CustomerId, o.BranchId, o.EmployeeId, DateTime.SpecifyKind(o.OrderDate, DateTimeKind.Utc),
                    o.Status, o.Total, o.TrackingNumber)).ToListAsync(ct);
            return Results.Ok(new Pagina<PedidoResumen>(filas, total, pagina.Page, pagina.PageSize));
        });

        app.MapGet("/api/sales/orders/{id:int}", async (int id, IAggregateRepository<Order> pedidos, CancellationToken ct) =>
            await pedidos.GetByIdOrDefaultAsync(IdDePedido.AGuid(id), ct) is { } o
                ? Results.Ok(PedidoRespuesta.De(o))
                : Results.Problem(statusCode: 404, title: $"No existe el pedido {id}"));
    }
}
