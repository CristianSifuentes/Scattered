using Musa.Shared.Communication.Messages;

namespace Musa.Shared.Communication.Consumer.Handler;

public interface IHandleMessage
{ 
    Task Handle(IMessage message, CancellationToken cancellationToken = default);
}
