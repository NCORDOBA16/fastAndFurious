using FastAndFurious.Application.Abstractions;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FastAndFurious.Api.Health;

/// <summary>Readiness de arranque: migraciones y seed verificados por <see cref="IReadinessState"/>.</summary>
internal sealed class StartupReadinessHealthCheck : IHealthCheck
{
    private readonly IReadinessState _readiness;

    /// <summary>Crea el check con el estado de readiness del proceso.</summary>
    public StartupReadinessHealthCheck(IReadinessState readiness)
    {
        _readiness = readiness;
    }

    /// <inheritdoc />
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (_readiness.IsReady)
        {
            return Task.FromResult(HealthCheckResult.Healthy("Migraciones y seed verificados."));
        }

        return Task.FromResult(HealthCheckResult.Unhealthy(
            _readiness.FailureReason ?? "La API aún no está lista."));
    }
}
