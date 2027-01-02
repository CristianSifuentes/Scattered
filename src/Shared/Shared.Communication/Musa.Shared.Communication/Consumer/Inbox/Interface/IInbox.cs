using System.Collections.Concurrent;

namespace Musa.Shared.Communication.Consumer.Inbox;

/// <summary>
/// Inbox (D6, paso 3.3): recuerda qué mensajes ya procesó cada consumer, para que una reentrega de RabbitMQ (que entrega
/// «al menos una vez») no repita el efecto. La clave es el <c>MessageIdentifier</c> del sobre.
///
/// Orden: PRIMERO el efecto del handler, DESPUÉS la marca. Sin transacciones (el Mongo de hoy es un servidor suelto, D21),
/// si el consumer cae entre los dos pasos el efecto puede repetirse UNA vez al reintentar; el orden contrario perdería el
/// mensaje. Por eso el efecto de un handler tiene que ser idempotente (un upsert, no un incremento). La garantía completa
/// llega con SQL Server, donde efecto y marca caben en una transacción.
/// </summary>
public interface IInbox
{
    Task<bool> AlreadyProcessed(string consumer, string messageIdentifier, CancellationToken cancellationToken = default);
    Task MarkProcessed(string consumer, string messageIdentifier, CancellationToken cancellationToken = default);
}
