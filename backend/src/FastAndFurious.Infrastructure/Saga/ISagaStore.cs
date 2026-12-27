namespace FastAndFurious.Infrastructure.Saga;

public interface ISagaStore
{
    Task<bool> HasCompletedAsync(long remesa, string etapa, CancellationToken ct);
    Task MarkCompletedAsync(long remesa, string etapa, string? detail, CancellationToken ct);
    Task WritePdfAsync(long remesa, byte[] pdf, CancellationToken ct);
    Task WriteDeadLetterAsync(long remesa, string etapa, string error, int attempts, CancellationToken ct);
    Task<IReadOnlyList<SagaStageRecord>> ListCompletedAsync(long remesa, CancellationToken ct);
}
