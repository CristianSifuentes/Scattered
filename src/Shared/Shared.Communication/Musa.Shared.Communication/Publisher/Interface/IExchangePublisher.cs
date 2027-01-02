using Musa.Shared.Communication.Messages;

namespace Musa.Shared.Communication.Publisher;

/// <summary>Publicar en un exchange elegido por llamada (un proceso con dos contextos, D20).</summary>
public interface IExchangePublisher<in TMessage>
{
    Task PublishTo(string exchange, TMessage message, string? routingKey = null, CancellationToken cancellationToken = default);
}
