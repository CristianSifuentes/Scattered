using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Musa.Contracts.Catalog;
using Musa.Services.Catalog.Data;
using Musa.Services.Catalog.Domain;

namespace Musa.Services.Catalog;

/// <summary>El barrido de reservas vencidas (R-reserva-vence): cada SweepSeconds, libera las pendientes que pasaron su plazo.</summary>
public class BarridoDeReservas(IServiceScopeFactory scopes, IOptions<ReservasOptions> opciones, ILogger<BarridoDeReservas> logger)
    : Microsoft.Extensions.Hosting.BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using IServiceScope scope = scopes.CreateScope();
                int liberadas = await scope.ServiceProvider.GetRequiredService<ServicioDeReservas>().VencerPendientes(DateTime.UtcNow);
                if (liberadas > 0) Console.Error.WriteLine($"[reservas] {liberadas} reserva(s) vencida(s): stock devuelto");
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Reservas: el barrido falló; se reintenta en la próxima vuelta");
            }
            try { await Task.Delay(TimeSpan.FromSeconds(opciones.Value.SweepSeconds), stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }
}
