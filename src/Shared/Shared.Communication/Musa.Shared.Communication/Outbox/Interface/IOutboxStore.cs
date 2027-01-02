using System.Text;
using Musa.Shared.Communication.Messages;
using Musa.Shared.Communication.Publisher.Domain;
using Musa.Shared.Communication.Publisher.Integration;
using Musa.Shared.Serialization;

namespace Musa.Shared.Communication.Outbox;

/// <summary>Dónde vive el outbox de un servicio: en su base, junto a sus datos.</summary>
public interface IOutboxStore
{
    Task<IReadOnlyList<OutboxMessage>> Pending(int max, CancellationToken cancellationToken = default);
    Task MarkPublished(string id, CancellationToken cancellationToken = default);
    Task MarkFailedAttempt(string id, CancellationToken cancellationToken = default);
}
