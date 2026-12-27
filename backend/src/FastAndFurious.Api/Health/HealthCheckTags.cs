namespace FastAndFurious.Api.Health;

/// <summary>Etiquetas de los health checks oficiales de ASP.NET Core.</summary>
internal static class HealthCheckTags
{
    /// <summary>Checks de liveness: el proceso está arriba, sin dependencia de SQL Server.</summary>
    public const string Live = "live";

    /// <summary>Checks de readiness: SQL Server alcanzable y verificación de migrate/seed.</summary>
    public const string Ready = "ready";
}
