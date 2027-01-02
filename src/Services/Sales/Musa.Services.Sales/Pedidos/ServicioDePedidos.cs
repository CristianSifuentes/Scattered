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
