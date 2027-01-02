using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Catalog;
using Musa.Services.Catalog.Data;

namespace Musa.Services.Catalog;

/// <summary>El relevo de las fichas: primero publica y RabbitMQ confirma, después avanza. Si cae en medio, repite: Read ignora lo repetido.</summary>
public class RelevoDeFichas(IServiceScopeFactory scopes, IIntegrationMessagePublisher publicador, ILogger<RelevoDeFichas> logger)
    : Microsoft.Extensions.Hosting.BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(1), TrasUnFallo = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            TimeSpan espera = Intervalo;
            try
            {
                if (await Anunciar(stoppingToken) == Fichas.Lote) continue;   // quedan más: sigue sin esperar
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                espera = TrasUnFallo;
                logger.LogWarning(ex, "Fichas: no se pudieron anunciar; se reintenta en {Segundos} s", espera.TotalSeconds);
            }
            try { await Task.Delay(espera, stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }

    private async Task<int> Anunciar(CancellationToken ct)
    {
        using IServiceScope scope = scopes.CreateScope();
        CatalogDb db = scope.ServiceProvider.GetRequiredService<CatalogDb>();
        long desde = await Fichas.Cursor(db, ct);
        List<ProductSnapshot> fichas = await Fichas.Pendientes(db, desde, ct);
        if (fichas.Count == 0) return 0;
        await publicador.PublishMany(fichas, routingKey: Escrituras.Clave<ProductSnapshot>(), cancellationToken: ct);
        await Fichas.Avanzar(db, desde, fichas[^1].Version, ct);
        return fichas.Count;
    }
}
