using Musa.Services.Orders.Aggregates;
using Musa.Shared.EventSourcing;
using Musa.Shared.EventSourcing.EventStores;

namespace Musa.Services.Orders.Data;

public interface IOrderRepository
{
    Task<OrderDetails> GetById(Guid id, CancellationToken cancellationToken = default(CancellationToken));
    Task<OrderDetails?> GetByIdOrDefault(Guid id, CancellationToken cancellationToken = default(CancellationToken));
    Task Save(OrderDetails orderDetails, CancellationToken cancellationToken = default(CancellationToken));
    /// <summary>Guarda los eventos con el mensaje que los anuncia en el documento del último (outbox, D21).</summary>
    Task Save(OrderDetails orderDetails, OutboxEntry outbox, CancellationToken cancellationToken = default(CancellationToken));
}
