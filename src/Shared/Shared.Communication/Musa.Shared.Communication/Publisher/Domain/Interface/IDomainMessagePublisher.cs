using Musa.Shared.Communication.Messages;

namespace Musa.Shared.Communication.Publisher.Domain;

public interface IDomainMessagePublisher
{
    Task Publish(object message, Metadata? metadata = null, string? routingKey = null, CancellationToken cancellationToken = default);
    Task PublishMany(IEnumerable<object> messages, Metadata? metadata = null, string? routingKey = null, CancellationToken cancellationToken = default);
}
