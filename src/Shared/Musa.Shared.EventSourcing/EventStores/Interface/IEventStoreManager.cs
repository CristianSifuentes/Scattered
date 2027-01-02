namespace Musa.Shared.EventSourcing.EventStores;

public interface IEventStoreManager
{
    /// <param name="outbox">El mensaje que anuncia el cambio: va dentro del documento del ÚLTIMO evento (una sola escritura, D21).</param>
    Task SaveEvents(Guid id, string aggregateType, IEnumerable<AggregateChange> events, int expectedVersion, CancellationToken cancellationToken = default(CancellationToken), OutboxEntry? outbox = null);
    Task<IEnumerable<AggregateChange>> GetEventsForAggregate(string aggregateType, Guid id, CancellationToken cancellationToken = default(CancellationToken));
}