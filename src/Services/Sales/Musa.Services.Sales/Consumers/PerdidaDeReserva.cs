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
