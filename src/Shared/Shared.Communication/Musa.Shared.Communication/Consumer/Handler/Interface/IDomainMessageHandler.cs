using Musa.Shared.Communication.Messages;

namespace Musa.Shared.Communication.Consumer.Handler;

public interface IDomainMessageHandler : IMessageHandler
{
}

public interface IDomainMessageHandler<TMessage> 
    : IMessageHandler<DomainMessage<TMessage>>, IDomainMessageHandler
{
}
