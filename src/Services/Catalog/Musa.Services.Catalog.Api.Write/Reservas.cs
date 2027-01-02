using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Musa.Contracts.Catalog;
using Musa.Services.Catalog.Data;
using Musa.Services.Catalog.Domain;

namespace Musa.Services.Catalog;

public class ReservasOptions
{
    /// <summary>Plazo de una reserva sin confirmar (anexo de contratos: 15 minutos).</summary>
    public int ExpiryMinutes { get; set; } = 15;
    /// <summary>Cada cuánto el barrido busca reservas vencidas.</summary>
    public int SweepSeconds { get; set; } = 30;
}

public record LineaReservada(int ProductId, int Quantity, decimal UnitPrice);
public record ReservaHecha(int OrderId, string Status, DateTime ExpiresUtc, IReadOnlyList<LineaReservada> Lines);

/// <summary>Resultado de reservar: Creada (201), Existente (200, idempotente), SinStock (409) o Invalida (400).</summary>
public record ResultadoDeReserva(string Tipo, ReservaHecha? Reserva = null, string? Detalle = null,
    Dictionary<string, string[]>? Errores = null);

/// <summary>
/// Reservas de stock (paso 4.3, D5). Atómica: en UNA transacción, cada línea hace
///   UPDATE Products SET Stock = Stock - q WHERE ProductId = p AND IsActive = 1 AND Stock &gt;= q
/// y si alguna no puede, se deshace todo (no reserva NINGUNA línea). SQL Server bloquea la fila del UPDATE: con dos
/// compradores por la última unidad, el segundo espera, vuelve a evaluar «Stock &gt;= q» y pierde (A-ultima-unidad).
/// Las líneas se procesan en orden de ProductId para que dos reservas cruzadas no se bloqueen mutuamente.
/// Idempotente por OrderId. Cada movimiento de stock publica StockChanged por el outbox.
/// </summary>
public class ServicioDeReservas(CatalogDb db, ISerializer serializer, IOptions<ReservasOptions> opciones)
{
    public async Task<ResultadoDeReserva> Reservar(ReservationRequest pedido)
    {
        var errores = ReglasDeReserva.Validar(pedido);
        if (errores.Count > 0) return new ResultadoDeReserva("Invalida", Errores: errores);

        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using IDbContextTransaction transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);

            Reservation? existente = await db.Reservations.SingleOrDefaultAsync(r => r.OrderId == pedido.OrderId);
            if (existente is not null)   // idempotente por OrderId
            {
                if (!ReglasDeReserva.RetieneStock(existente.Status))
                    return new ResultadoDeReserva("SinStock", Detalle: $"La reserva del pedido {pedido.OrderId} ya está {existente.Status}.");
                return new ResultadoDeReserva("Existente", await Leer(existente));
            }

            DateTime ahora = DateTime.UtcNow;
            var reserva = new Reservation { OrderId = pedido.OrderId, Status = Estados.Pending, CreatedUtc = ahora,
                ExpiresUtc = ahora.AddMinutes(opciones.Value.ExpiryMinutes) };
            db.Reservations.Add(reserva);
            var lineas = new List<LineaReservada>();
            foreach (ReservationLineRequest linea in pedido.Lines.OrderBy(l => l.ProductId))
            {
                // SAGA, paso 1: aquí aparta el stock (resta la cantidad); la reserva queda Pending
                (int anterior, int nuevo, decimal precio)? fila = await Mover(transaccion, linea.ProductId, -linea.Quantity);
                if (fila is null)
                {
                    await transaccion.RollbackAsync();   // todas o ninguna (R-reserva-atomica)
                    return new ResultadoDeReserva("SinStock",
                        Detalle: $"Sin stock suficiente (o retirado) para el producto {linea.ProductId}: no se reservó ninguna línea.");
                }
                db.ReservationLines.Add(new ReservationLine { OrderId = pedido.OrderId, ProductId = linea.ProductId,
                    Quantity = linea.Quantity, UnitPrice = fila.Value.precio });   // la foto del precio
                db.Outbox.Add(Escrituras.Mensaje(new StockChanged(linea.ProductId, fila.Value.anterior, fila.Value.nuevo,
                    "Reservation", pedido.OrderId), serializer));
                lineas.Add(new LineaReservada(linea.ProductId, linea.Quantity, fila.Value.precio));
            }
            await db.SaveChangesAsync();
            await transaccion.CommitAsync();
            return new ResultadoDeReserva("Creada", new ReservaHecha(reserva.OrderId, reserva.Status, reserva.ExpiresUtc, lineas));
        });
    }

    /// <summary>
    /// Devuelve el stock de una reserva que lo retiene y la deja en «Released» (cancelación o fallo) o «Expired» (el
    /// barrido). Empieza con UNA actualización condicional del estado (A-reserva-vence-al-confirmar): vencer solo toma una
    /// pendiente, liberar una pendiente o confirmada; si la confirmación llegó primero, el barrido no la toca. Idempotente.
    /// </summary>
    public async Task<bool> Liberar(int orderId, string estadoFinal)
    {
        string[] desde = estadoFinal == Estados.Expired ? [Estados.Pending] : [Estados.Pending, Estados.Confirmed];
        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using IDbContextTransaction transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
            int tomadas = await db.Reservations.Where(r => r.OrderId == orderId && desde.Contains(r.Status))
                .ExecuteUpdateAsync(x => x.SetProperty(r => r.Status, estadoFinal));
            if (tomadas == 0) return false;   // no retenía stock, o alguien más decidió antes

            foreach (ReservationLine linea in await db.ReservationLines.Where(l => l.OrderId == orderId).OrderBy(l => l.ProductId).ToListAsync())
            {
                // SAGA, compensación: aquí devuelve el stock (suma la cantidad que se había apartado)
                (int anterior, int nuevo, decimal precio)? fila = await Mover(transaccion, linea.ProductId, +linea.Quantity, soloActivos: false);
                if (fila is not null)
                    db.Outbox.Add(Escrituras.Mensaje(new StockChanged(linea.ProductId, fila.Value.anterior, fila.Value.nuevo,
                        "Release", orderId), serializer));
            }
            await db.SaveChangesAsync();
            await transaccion.CommitAsync();
            return true;
        });
    }

    public record LineaAConfirmar(int ProductId, int Quantity);

    /// <summary>
    /// Confirma la reserva de un pedido creado (paso 6.4, al recibir OrderCreated). Una sola actualización condicional
    /// decide entre confirmar y vencer. Si la reserva ya venció (o no existe), reserva de nuevo con las líneas del pedido; si
    /// ya no hay stock, publica ReservationLost y Sales mueve el pedido a Failed. Nunca queda una pieza vendida y devuelta.
    /// Devuelve qué pasó: Confirmada, YaConfirmada, Rehecha, Perdida o Liberada (el pedido se canceló antes).
    /// </summary>
    public async Task<string> Confirmar(int orderId, IReadOnlyList<LineaAConfirmar> lineas)
    {
        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using (IDbContextTransaction transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted))
            {
                // SAGA, paso 3: aquí confirma la reserva (Pending → Confirmed); el stock no cambia, ya se había apartado
                int confirmadas = await db.Reservations.Where(r => r.OrderId == orderId && r.Status == Estados.Pending)
                    .ExecuteUpdateAsync(x => x.SetProperty(r => r.Status, Estados.Confirmed));
                if (confirmadas == 1) { await transaccion.CommitAsync(); return "Confirmada"; }

                Reservation? reserva = await db.Reservations.SingleOrDefaultAsync(r => r.OrderId == orderId);
                string decision = ReglasDeReserva.AlConfirmar(reserva?.Status);
                if (decision != "Rehacer") return decision;

                // Venció (o nunca llegó): reservar de nuevo, todas las líneas o ninguna.
                DateTime ahora = DateTime.UtcNow;
                if (reserva is null)
                    db.Reservations.Add(reserva = new Reservation { OrderId = orderId, CreatedUtc = ahora, ExpiresUtc = ahora });
                reserva.Status = Estados.Confirmed;
                bool tieneLineas = await db.ReservationLines.AnyAsync(l => l.OrderId == orderId);
                foreach (LineaAConfirmar linea in lineas.OrderBy(l => l.ProductId))
                {
                    (int anterior, int nuevo, decimal precio)? fila = await Mover(transaccion, linea.ProductId, -linea.Quantity);
                    if (fila is null) { await transaccion.RollbackAsync(); goto Perdida; }
                    if (!tieneLineas)
                        db.ReservationLines.Add(new ReservationLine { OrderId = orderId, ProductId = linea.ProductId, Quantity = linea.Quantity,
                            UnitPrice = fila.Value.precio });
                    db.Outbox.Add(Escrituras.Mensaje(new StockChanged(linea.ProductId, fila.Value.anterior, fila.Value.nuevo,
                        "Reservation", orderId), serializer));
                }
                await db.SaveChangesAsync();
                await transaccion.CommitAsync();
                return "Rehecha";
            }

            Perdida:
            db.ChangeTracker.Clear();
            await using (IDbContextTransaction aviso = await db.Database.BeginTransactionAsync())
            {
                db.Outbox.Add(Escrituras.Mensaje(new ReservationLost(orderId, lineas.Select(l => l.ProductId).ToList(), DateTime.UtcNow), serializer));
                await db.SaveChangesAsync();
                await aviso.CommitAsync();
            }
            return "Perdida";
        });
    }

    /// <summary>Regla R-reserva-vence: libera como «Expired» las reservas pendientes que pasaron su plazo.</summary>
    public async Task<int> VencerPendientes(DateTime ahoraUtc)
    {
        List<int> vencidas = await db.Reservations.AsNoTracking()
            .Where(r => r.Status == Estados.Pending && r.ExpiresUtc <= ahoraUtc).Select(r => r.OrderId).ToListAsync();
        int liberadas = 0;
        // SAGA, plan de respaldo: nadie confirmó a tiempo; aquí la reserva vence y se devuelve el stock
        foreach (int orderId in vencidas)
            if (await Liberar(orderId, Estados.Expired)) liberadas++;
        return liberadas;
    }

    private async Task<ReservaHecha> Leer(Reservation r) => new(r.OrderId, r.Status, r.ExpiresUtc,
        await db.ReservationLines.AsNoTracking().Where(l => l.OrderId == r.OrderId).OrderBy(l => l.ProductId)
            .Select(l => new LineaReservada(l.ProductId, l.Quantity, l.UnitPrice)).ToListAsync());

    private Task<(int anterior, int nuevo, decimal precio)?> Mover(IDbContextTransaction transaccion, int productId, int delta,
        bool soloActivos = true) => MovimientoDeStock.Mover(db, transaccion, productId, delta, soloActivos);
}

/// <summary>
/// El ÚNICO sitio que cambia el stock: lo usan las reservas y el ajuste manual (D32, R-ajuste-atomico). La suma la hace la
/// base dentro del UPDATE; leer, sumar en memoria y escribir el total perdía los cambios que entraban en medio.
/// </summary>
public static class MovimientoDeStock
{
    /// <summary>
    /// Mueve el stock de un producto en la transacción en curso, con un UPDATE condicional (nunca negativo). Devuelve stock
    /// anterior, nuevo y precio del día, o null si no se pudo (sin stock suficiente, o retirado al reservar).
    /// </summary>
    public static async Task<(int anterior, int nuevo, decimal precio)?> Mover(CatalogDb db, IDbContextTransaction transaccion, int productId, int delta,
        bool soloActivos = true)
    {
        DbConnection conexion = db.Database.GetDbConnection();
        await using DbCommand comando = conexion.CreateCommand();
        comando.Transaction = transaccion.GetDbTransaction();
        comando.CommandText =
            "UPDATE dbo.Products SET Stock = Stock + @delta " +
            "OUTPUT deleted.Stock, inserted.Stock, inserted.Price " +
            "WHERE ProductId = @id AND Stock + @delta >= 0" + (soloActivos ? " AND IsActive = 1" : "");
        AgregarParametro(comando, "@delta", delta);
        AgregarParametro(comando, "@id", productId);
        await using DbDataReader lector = await comando.ExecuteReaderAsync();
        if (!await lector.ReadAsync()) return null;
        return (lector.GetInt32(0), lector.GetInt32(1), lector.GetDecimal(2));
    }

    private static void AgregarParametro(DbCommand comando, string nombre, object valor)
    {
        DbParameter p = comando.CreateParameter();
        p.ParameterName = nombre;
        p.Value = valor;
        comando.Parameters.Add(p);
    }
}

/// <summary>El barrido de reservas vencidas (R-reserva-vence): cada SweepSeconds, libera las pendientes que pasaron su plazo.</summary>
public class BarridoDeReservas(IServiceScopeFactory scopes, IOptions<ReservasOptions> opciones, ILogger<BarridoDeReservas> logger)
    : Microsoft.Extensions.Hosting.BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using IServiceScope scope = scopes.CreateScope();
                int liberadas = await scope.ServiceProvider.GetRequiredService<ServicioDeReservas>().VencerPendientes(DateTime.UtcNow);
                if (liberadas > 0) Console.Error.WriteLine($"[reservas] {liberadas} reserva(s) vencida(s): stock devuelto");
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Reservas: el barrido falló; se reintenta en la próxima vuelta");
            }
            try { await Task.Delay(TimeSpan.FromSeconds(opciones.Value.SweepSeconds), stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }
}

/// <summary>
/// Catalog escucha a Sales (paso 6.4, cola catalog-sales con inbox en musa_catalog): OrderCreated confirma la reserva;
/// OrderCancelled y OrderFailed la liberan (la compensación de la saga, decidida por evento: estación 6, sección 2).
/// El registro de handlers lo crea una vez: abre un scope por mensaje.
/// </summary>
public class EventosDeVentas(IServiceScopeFactory scopes) :
    IIntegrationMessageHandler<Musa.Contracts.Sales.OrderCreated>, IIntegrationMessageHandler<Musa.Contracts.Sales.OrderCancelled>,
    IIntegrationMessageHandler<Musa.Contracts.Sales.OrderFailed>
{
    // SAGA, paso 3: aquí Catalog se entera por RabbitMQ de que el pedido se creó, y confirma la reserva
    public async Task Handle(IntegrationMessage<Musa.Contracts.Sales.OrderCreated> m, CancellationToken ct = default)
    {
        using IServiceScope scope = scopes.CreateScope();
        string resultado = await scope.ServiceProvider.GetRequiredService<ServicioDeReservas>().Confirmar(m.Content.OrderId,
            m.Content.Lines.Select(l => new ServicioDeReservas.LineaAConfirmar(l.ProductId, l.Quantity)).ToList());
        if (resultado is not "Confirmada") Console.Error.WriteLine($"[reservas] pedido {m.Content.OrderId}: {resultado}");
    }

    // SAGA, compensación: aquí Catalog se entera por RabbitMQ de que el pedido se canceló o falló, y devuelve el stock
    public Task Handle(IntegrationMessage<Musa.Contracts.Sales.OrderCancelled> m, CancellationToken ct = default) => Liberar(m.Content.OrderId);
    public Task Handle(IntegrationMessage<Musa.Contracts.Sales.OrderFailed> m, CancellationToken ct = default) => Liberar(m.Content.OrderId);

    private async Task Liberar(int orderId)
    {
        using IServiceScope scope = scopes.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ServicioDeReservas>().Liberar(orderId, Estados.Released);
    }
}

public static class ReservasEndpoints
{
    /// <summary>
    /// POST /api/catalog/reservations y DELETE /api/catalog/reservations/{orderId}: SOLO de servicio a servicio (Sales, en
    /// su saga). Nunca se publican en un gateway (estación 6, sección 2).
    /// </summary>
    public static void MapReservas(this WebApplication app)
    {
        app.MapPost("/api/catalog/reservations", async (ReservationRequest pedido, ServicioDeReservas reservas) =>
            await reservas.Reservar(pedido) switch
            {
                { Tipo: "Creada", Reserva: { } r } => Results.Created($"/api/catalog/reservations/{r.OrderId}", r),
                { Tipo: "Existente", Reserva: { } r } => Results.Ok(r),
                { Tipo: "Invalida", Errores: { } e } => Results.ValidationProblem(e),
                { Detalle: var d } => Results.Problem(statusCode: 409, title: d)
            });

        app.MapDelete("/api/catalog/reservations/{orderId:int}", async (int orderId, ServicioDeReservas reservas) =>
        {
            await reservas.Liberar(orderId, Estados.Released);
            return Results.NoContent();   // liberada, o ya no retenía nada (idempotente)
        });
    }
}
