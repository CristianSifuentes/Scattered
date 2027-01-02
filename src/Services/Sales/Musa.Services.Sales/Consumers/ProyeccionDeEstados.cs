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
