using Musa.Services.Orders.Aggregates;
using Musa.Shared.EventSourcing;
using Musa.Shared.EventSourcing.EventStores;

namespace Musa.Services.Orders.Data;

public class OrderRepository : AggregateRepository<OrderDetails>, IOrderRepository
{
    public OrderRepository(IEventStore eventStore) : base(eventStore)
    {
    }

    public async Task<OrderDetails> GetById(Guid id, CancellationToken cancellationToken = default(CancellationToken))
        => await GetByIdAsync(id, cancellationToken);

    public async Task<OrderDetails?> GetByIdOrDefault(Guid id,
        CancellationToken cancellationToken = default(CancellationToken))
        => await GetByIdOrDefaultAsync(id, cancellationToken);

    public async Task Save(OrderDetails orderDetails, CancellationToken cancellationToken = default(CancellationToken))
        => await SaveAsync(orderDetails, cancellationToken);

    public async Task Save(OrderDetails orderDetails, OutboxEntry outbox, CancellationToken cancellationToken = default(CancellationToken))
        => await SaveAsync(orderDetails, outbox, cancellationToken);
}
