using static Musa.Shared.Discovery.DiscoveryServices;

namespace Musa.API.Public.Tienda;

/// <summary>Tras un fallo de Catalog.Api.Read, no se le pregunta durante un rato: sin esto, cada visita esperaría al que no responde.</summary>
public class PausaDeLectura(TimeProvider? reloj = null)
{
    public static readonly TimeSpan Duracion = TimeSpan.FromSeconds(10);
    private readonly TimeProvider _reloj = reloj ?? TimeProvider.System;
    private long _hasta;

    public bool Activa => _reloj.GetUtcNow().UtcTicks < Interlocked.Read(ref _hasta);
    public void Empezar() => Interlocked.Exchange(ref _hasta, (_reloj.GetUtcNow() + Duracion).UtcTicks);
}
