using System.Diagnostics;
using System.Reflection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Musa.Shared.Communication.Consumer.Inbox;
using Musa.Shared.Communication.Messages;

namespace Musa.Shared.Communication.Consumer.Handler;

public class HandleMessage  : IHandleMessage
{
    /// <summary>
    /// Fuente de trazas de la mensajería (paso 3.4b). Al procesar un mensaje que trae Traceparent se abre una actividad HIJA
    /// de esa traza: lo que el handler publique después lleva la misma traza (antes salía sin Traceparent, pendiente del 3.1).
    /// </summary>
    public static readonly ActivitySource Fuente = new("Musa.Messaging");

    private readonly IMessageHandlerRegistry _messageHandlerRegistry;
    private readonly IInbox _inbox;
    private readonly string _consumer;
    private readonly ILogger<HandleMessage> _logger;

    public HandleMessage(IMessageHandlerRegistry messageHandlerRegistry, IInbox inbox, IHostEnvironment environment,
        ILogger<HandleMessage> logger)
    {
        _messageHandlerRegistry = messageHandlerRegistry;
        _inbox = inbox;
        _consumer = environment.ApplicationName;   // p. ej. Musa.Services.Orders.Consumer
        _logger = logger;
    }

    public async Task Handle(IMessage message, CancellationToken cancellationToken = default)
    {
        if (message == null) throw new ArgumentNullException(nameof(message));
        using Activity? actividad = ContinuarTraza(message);

        // Inbox (paso 3.3): un mensaje ya procesado no se vuelve a procesar. Se confirma igual (el receptor hace el ack).
        string? id = Identificador(message);
        if (id is not null && await _inbox.AlreadyProcessed(_consumer, id, cancellationToken))
        {
            _logger.LogInformation("Inbox: el mensaje {MessageIdentifier} ({Name}) ya se procesó; se ignora la reentrega",
                id, Nombre(message));
            return;
        }

        await Invocar(message, cancellationToken);   // primero el efecto…

        if (id is not null)
            await _inbox.MarkProcessed(_consumer, id, cancellationToken);   // …después la marca (ver IInbox)
    }

    private Task Invocar(IMessage message, CancellationToken cancellationToken)
    {
        Type messageType = message.GetType();
        var handlerType = typeof(IMessageHandler<>).MakeGenericType(messageType);
        List<IMessageHandler> handlers = _messageHandlerRegistry.GetMessageHandlerForType(handlerType, messageType).ToList();

        foreach (IMessageHandler handler in handlers)
        {
            Type messageHandlerType = handler.GetType();

            MethodInfo? handle = messageHandlerType.GetMethods()
                .Where(methodInfo => methodInfo.Name == nameof(IMessageHandler<object>.Handle))
                .FirstOrDefault(info => info.GetParameters()
                    .Select(parameter => parameter.ParameterType)
                    .Contains(message.GetType()));

            if (handle != null)
                return (Task)handle.Invoke(handler, new object[] { message, cancellationToken })!;
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Continúa la traza de quien publicó. Si nadie escucha la fuente (sin OpenTelemetry), igual crea la actividad: Activity.Current
    /// debe existir para que MetadataFactory propague el Traceparent en lo que el handler publique.
    /// </summary>
    private static Activity? ContinuarTraza(IMessage message)
    {
        string? traceparent = (message.GetType().GetProperty("Metadata")?.GetValue(message) as Metadata)?.Traceparent;
        if (string.IsNullOrEmpty(traceparent)) return null;
        string nombre = $"procesar {Nombre(message)}";
        return Fuente.StartActivity(nombre, ActivityKind.Consumer, traceparent)
               ?? new Activity(nombre).SetParentId(traceparent).Start();
    }

    private static string? Identificador(IMessage message) => message switch
    {
        IntegrationMessage i => i.MessageIdentifier,
        DomainMessage d => d.MessageIdentifier,
        _ => null
    };

    private static string Nombre(IMessage message) => message switch
    {
        IntegrationMessage i => i.Name,
        DomainMessage d => d.Name,
        _ => message.GetType().Name
    };
}
