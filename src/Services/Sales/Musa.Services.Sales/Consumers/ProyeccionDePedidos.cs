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
