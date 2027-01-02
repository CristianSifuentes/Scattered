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
