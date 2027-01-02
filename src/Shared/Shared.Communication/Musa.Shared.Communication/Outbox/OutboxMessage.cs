using System.Text;
using Musa.Shared.Communication.Messages;
using Musa.Shared.Communication.Publisher.Domain;
using Musa.Shared.Communication.Publisher.Integration;
using Musa.Shared.Serialization;

namespace Musa.Shared.Communication.Outbox;

/// <summary>
/// Un mensaje guardado en el outbox (D6, paso 3.4): el SOBRE completo ya armado y serializado, con su MessageIdentifier y su
/// traza. Se guarda en la misma transacción que el cambio que lo produce; el relevo lo publica después con los mismos bytes,
/// así que una republicación lleva el mismo MessageIdentifier y el inbox del consumer la reconoce.
/// </summary>
public sealed class OutboxMessage
{
    public string Id { get; set; } = null!;              // = MessageIdentifier del sobre
    public string MessageType { get; set; } = null!;     // tipo del sobre, p. ej. DomainMessage<ProductCreated>
    public string Payload { get; set; } = null!;         // el sobre serializado (JSON)
    public string? RoutingKey { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime? PublishedUtc { get; set; }           // null = pendiente
    public int Attempts { get; set; }

    /// <summary>Un mensaje de dominio listo para el outbox.</summary>
    public static OutboxMessage Domain(object content, string? routingKey, ISerializer serializer) =>
        Crear(DomainMessageMapper.MapToMessage(content, MetadataFactory.ForPublish(null)), routingKey, serializer);

    /// <summary>Un mensaje de integración listo para el outbox.</summary>
    public static OutboxMessage Integration(object content, string? routingKey, ISerializer serializer) =>
        Crear(IntegrationMessageMapper.MapToMessage(content, MetadataFactory.ForPublish(null)), routingKey, serializer);

    private static OutboxMessage Crear(IMessage sobre, string? routingKey, ISerializer serializer) => new()
    {
        Id = sobre switch { DomainMessage d => d.MessageIdentifier, IntegrationMessage i => i.MessageIdentifier, _ => Guid.NewGuid().ToString() },
        MessageType = sobre.GetType().AssemblyQualifiedName!,
        Payload = Encoding.UTF8.GetString(serializer.SerializeObjectToByteArray(sobre)),
        RoutingKey = routingKey,
        CreatedUtc = DateTime.UtcNow
    };
}
