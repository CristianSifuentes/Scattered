using Microsoft.Extensions.Diagnostics.HealthChecks;
using Musa.Services.Sales;

sealed class BaseDeVentas(SalesDb db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken) ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("musa_sales no responde");
}
