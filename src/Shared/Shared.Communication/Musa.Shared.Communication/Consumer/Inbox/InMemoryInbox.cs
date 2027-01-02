using System.Collections.Concurrent;

namespace Musa.Shared.Communication.Consumer.Inbox;

/// <summary>
/// Inbox en memoria del proceso: el que se usa si el servicio no registra otro. Evita duplicados mientras el proceso vive,
/// pero se olvida al reiniciar: sirve para consumers sin efectos que guardar (Subscriptions.Consumer hoy solo escribe
/// en consola). Un consumer que escribe en una base usa el inbox de esa base (AddMongoInbox).
/// </summary>
public sealed class InMemoryInbox : IInbox
{
    private readonly ConcurrentDictionary<string, DateTime> _vistos = new();

    public Task<bool> AlreadyProcessed(string consumer, string messageIdentifier, CancellationToken cancellationToken = default) =>
        Task.FromResult(_vistos.ContainsKey(Clave(consumer, messageIdentifier)));

    public Task MarkProcessed(string consumer, string messageIdentifier, CancellationToken cancellationToken = default)
    {
        _vistos[Clave(consumer, messageIdentifier)] = DateTime.UtcNow;
        return Task.CompletedTask;
    }

    private static string Clave(string consumer, string messageIdentifier) => $"{consumer}:{messageIdentifier}";
}
