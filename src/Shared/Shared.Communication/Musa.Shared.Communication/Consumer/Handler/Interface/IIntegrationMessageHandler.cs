using Musa.Shared.Communication.Messages;

namespace Musa.Shared.Communication.Consumer.Handler;

public interface IIntegrationMessageHandler : IMessageHandler
{
}

public interface IIntegrationMessageHandler<TMessage> 
    : IMessageHandler<IntegrationMessage<TMessage>>, IIntegrationMessageHandler
{
}
