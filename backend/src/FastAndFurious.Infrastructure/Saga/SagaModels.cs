namespace FastAndFurious.Infrastructure.Saga;

public static class SagaStages
{
    public const string Pdf = "pdf";
    public const string Dian = "dian";
    public const string Notificacion = "notificacion";
    public const string Auditoria = "auditoria";
}

public sealed class SagaWorkItem
{
    public required Guid VentaId { get; init; }
    public required long Remesa { get; init; }
    public required DateTime SoldAtUtc { get; init; }
}

public sealed class SagaStageRecord
{
    public required long Remesa { get; init; }
    public required string Etapa { get; init; }
    public required DateTime CompletedAtUtc { get; init; }
    public string? Detail { get; init; }
}
