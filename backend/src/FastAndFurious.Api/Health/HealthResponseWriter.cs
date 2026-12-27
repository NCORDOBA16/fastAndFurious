using FastAndFurious.Application.Contracts;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FastAndFurious.Api.Health;

/// <summary>Arma respuestas de health checks con el Response Pattern del proyecto.</summary>
internal static class HealthResponseWriter
{
    /// <summary>Cuerpo de liveness: el proceso responde, sin detalle de base de datos.</summary>
    public static IResult Live(HealthReport report)
    {
        if (report.Status == HealthStatus.Healthy)
        {
            return Results.Json(
                ApiResponse<LiveResponse>.Ok(new LiveResponse("live"), "Vivo"),
                statusCode: StatusCodes.Status200OK);
        }

        return Results.Json(
            ApiResponse.Fail(StatusCodes.Status503ServiceUnavailable, "El proceso no está vivo."),
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    /// <summary>Cuerpo agregado con cada check, incluida la base de datos.</summary>
    public static IResult Aggregate(HealthReport report)
    {
        var healthy = report.Status == HealthStatus.Healthy;
        var statusCode = healthy ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable;
        var entries = report.Entries.ToDictionary(
            pair => pair.Key,
            pair => new HealthEntryResponse(
                pair.Value.Status.ToString(),
                pair.Value.Description,
                pair.Value.Duration.TotalMilliseconds),
            StringComparer.Ordinal);
        var payload = new ApiResponse<HealthReportResponse>
        {
            Errors = healthy
                ? []
                : report.Entries
                    .Where(entry => entry.Value.Status != HealthStatus.Healthy)
                    .Select(entry => entry.Key)
                    .ToArray(),
            Message = report.Status.ToString(),
            Data = new HealthReportResponse(report.Status.ToString(), entries),
            Succeeded = healthy,
            HttpCode = statusCode
        };

        return Results.Json(payload, statusCode: statusCode);
    }
}
