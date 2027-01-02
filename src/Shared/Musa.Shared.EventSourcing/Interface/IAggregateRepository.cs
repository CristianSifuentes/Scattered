using System.Runtime.Serialization;
using Musa.Shared.EventSourcing.EventStores;

namespace Musa.Shared.EventSourcing;

public interface IAggregateRepository<TAggregate>
{
    Task<TAggregate> GetByIdAsync(Guid id, CancellationToken cancellationToken = default(CancellationToken));
    Task<TAggregate?> GetByIdOrDefaultAsync(Guid id, CancellationToken cancellationToken = default(CancellationToken));
    Task SaveAsync(TAggregate aggregate, CancellationToken cancellationToken = default(CancellationToken));
    /// <summary>Guarda los eventos y, en el documento del último, el mensaje que los anuncia (outbox, D21).</summary>
    Task SaveAsync(TAggregate aggregate, OutboxEntry outbox, CancellationToken cancellationToken = default(CancellationToken));
}
