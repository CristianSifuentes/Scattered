namespace Musa.Shared.EventSourcing.EventStores;

public interface IEventStore
{
    Task SaveEvents(string aggregateType, Guid aggregateId, IList<AggregateChange> events, int expectedVersion,
        CancellationToken cancellationToken = default(CancellationToken), OutboxEntry? outbox = null);

    Task<IEnumerable<AggregateChange>> GetEventsForAggregate(string aggregateType, Guid aggregateId,
        CancellationToken cancellationToken = default(CancellationToken));
}
