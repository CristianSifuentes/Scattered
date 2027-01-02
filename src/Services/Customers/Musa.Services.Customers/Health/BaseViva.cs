using Microsoft.Extensions.Diagnostics.HealthChecks;

/// <summary>/health incluye las dos bases: si una no responde, el proceso no está sano.</summary>
sealed class BaseViva<T>(T db) : IHealthCheck where T : Microsoft.EntityFrameworkCore.DbContext
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken) ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy($"{typeof(T).Name} no responde");
}
