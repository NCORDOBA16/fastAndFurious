using FastAndFurious.Api.Middleware;
using FastAndFurious.Application.Abstractions;
using FastAndFurious.Application.Contracts;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FastAndFurious.Api.Health;

/// <summary>Mapea liveness, readiness y el reporte agregado con health checks oficiales.</summary>
public static class HealthEndpoints
{
    /// <summary>Registra GET /health/live, GET /health/ready y GET /health.</summary>
    public static void MapHealthEndpoints(this WebApplication app)
    {
        app.MapGet("/health/live", async (HealthCheckService healthChecks, CancellationToken cancellationToken) =>
            {
                var report = await healthChecks.CheckHealthAsync(
                    registration => registration.Tags.Contains(HealthCheckTags.Live),
                    cancellationToken);
                return HealthResponseWriter.Live(report);
            })
            .AllowAnonymous()
            .WithName("HealthLive")
            .WithTags("Health")
            .WithSummary("Liveness anónimo")
            .WithDescription("Responde 200 si el proceso está en ejecución. No consulta SQL Server. El cuerpo usa el Response Pattern.")
            .Produces<ApiResponse<LiveResponse>>(StatusCodes.Status200OK)
            .Produces<ApiResponse>(StatusCodes.Status503ServiceUnavailable);

        app.MapGet("/health/ready", async (
                HealthCheckService healthChecks,
                IReadinessState readiness,
                CancellationToken cancellationToken) =>
            {
                var report = await healthChecks.CheckHealthAsync(
                    registration => registration.Tags.Contains(HealthCheckTags.Ready),
                    cancellationToken);

                if (!readiness.IsReady || report.Status != HealthStatus.Healthy)
                {
                    var reason = readiness.FailureReason
                        ?? report.Entries.Values
                            .Where(entry => entry.Status != HealthStatus.Healthy)
                            .Select(entry => entry.Description)
                            .FirstOrDefault(description => !string.IsNullOrWhiteSpace(description))
                        ?? "La API aún no está lista.";
                    return ResponsePatternResults.Fail(StatusCodes.Status503ServiceUnavailable, reason);
                }

                return ResponsePatternResults.Ok(new ReadyResponse("ready"), "Lista");
            })
            .AllowAnonymous()
            .WithName("HealthReady")
            .WithTags("Health")
            .WithSummary("Readiness anónimo")
            .WithDescription("Responde 200 solo si SQL Server es alcanzable y migraciones y seed fueron verificados. Conserva el contrato { data.status = ready } usado por Docker.")
            .Produces<ApiResponse<ReadyResponse>>(StatusCodes.Status200OK)
            .Produces<ApiResponse>(StatusCodes.Status503ServiceUnavailable);

        app.MapGet("/health", async (HealthCheckService healthChecks, CancellationToken cancellationToken) =>
            {
                var report = await healthChecks.CheckHealthAsync(cancellationToken);
                return HealthResponseWriter.Aggregate(report);
            })
            .AllowAnonymous()
            .WithName("HealthAggregate")
            .WithTags("Health")
            .WithSummary("Reporte agregado de salud")
            .WithDescription("Incluye liveness, SQL Server/EF DbContext y la verificación de migrate/seed. 503 si algún check está Unhealthy. El cuerpo usa el Response Pattern.")
            .Produces<ApiResponse<HealthReportResponse>>(StatusCodes.Status200OK)
            .Produces<ApiResponse<HealthReportResponse>>(StatusCodes.Status503ServiceUnavailable);
    }
}
