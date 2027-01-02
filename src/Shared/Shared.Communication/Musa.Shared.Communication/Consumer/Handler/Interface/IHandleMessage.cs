using System.Diagnostics;
using System.Reflection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Musa.Shared.Communication.Consumer.Inbox;
using Musa.Shared.Communication.Messages;

namespace Musa.Shared.Communication.Consumer.Handler;

public interface IHandleMessage
{ 
    Task Handle(IMessage message, CancellationToken cancellationToken = default);
}
