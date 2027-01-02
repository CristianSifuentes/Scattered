namespace Musa.Shared.EventSourcing.EventStores;

public class EventStore : IEventStore
{
    private readonly IEventStoreManager _eventStoreManager;

    public EventStore(IEventStoreManager eventStoreManager)
    {
        _eventStoreManager = eventStoreManager;
    }

    public async Task SaveEvents(string aggregateType, Guid aggregateId, IList<AggregateChange> events,
        int expectedVersion, CancellationToken cancellationToken = default(CancellationToken), OutboxEntry? outbox = null)
    {
        await _eventStoreManager.SaveEvents(aggregateId, aggregateType, events, expectedVersion, cancellationToken, outbox);
    }

    public Task<IEnumerable<AggregateChange>> GetEventsForAggregate(string aggregateType, Guid aggregateId,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        return _eventStoreManager.GetEventsForAggregate(aggregateType, aggregateId, cancellationToken);
    }
}
