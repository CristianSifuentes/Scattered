using System.Collections.Concurrent;

namespace Musa.Shared.Communication.Consumer.Handler;

public interface IMessageHandlerRegistry
{
    IEnumerable<IMessageHandler> GetMessageHandlerForType(Type messageHandlerType, Type messageType);
}
