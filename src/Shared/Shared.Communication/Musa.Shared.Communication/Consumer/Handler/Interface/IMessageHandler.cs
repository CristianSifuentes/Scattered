using Musa.Shared.Communication.Messages;

namespace Musa.Shared.Communication.Consumer.Handler;

public interface IMessageHandler
{
}

public interface IMessageHandler<in TMessage> : IMessageHandler
{
    Task Handle(TMessage message, CancellationToken cancelToken = default(CancellationToken));
}
