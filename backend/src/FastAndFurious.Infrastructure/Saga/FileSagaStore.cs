using System.Text.Json;

namespace FastAndFurious.Infrastructure.Saga;

public sealed class FileSagaStore : ISagaStore
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };
    private readonly string _root;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public FileSagaStore()
        : this(ResolveRoot())
    {
    }

    public FileSagaStore(string root)
    {
        _root = root;
    }

    public async Task<bool> HasCompletedAsync(long remesa, string etapa, CancellationToken ct)
    {
        var path = StagePath(remesa, etapa);
        return File.Exists(path);
    }

    public async Task MarkCompletedAsync(long remesa, string etapa, string? detail, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            Directory.CreateDirectory(Path.Combine(_root, "state"));
            var record = new SagaStageRecord
            {
                Remesa = remesa,
                Etapa = etapa,
                CompletedAtUtc = DateTime.UtcNow,
                Detail = detail
            };
            await File.WriteAllTextAsync(StagePath(remesa, etapa), JsonSerializer.Serialize(record, Json), ct);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task WritePdfAsync(long remesa, byte[] pdf, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.Combine(_root, "pdfs"));
        var path = Path.Combine(_root, "pdfs", $"{remesa}.pdf");
        if (File.Exists(path))
        {
            return;
        }

        await File.WriteAllBytesAsync(path, pdf, ct);
    }

    public async Task WriteDeadLetterAsync(long remesa, string etapa, string error, int attempts, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.Combine(_root, "dlq"));
        var payload = JsonSerializer.Serialize(new
        {
            remesa,
            etapa,
            error,
            attempts,
            deadLetteredAtUtc = DateTime.UtcNow
        }, Json);
        var path = Path.Combine(_root, "dlq", $"{DateTime.UtcNow:yyyyMMddHHmmssfff}-{remesa}-{etapa}.json");
        await File.WriteAllTextAsync(path, payload, ct);
        Console.WriteLine(JsonSerializer.Serialize(new { eventType = "saga-dlq", remesa, etapa, error, attempts }));
    }

    public Task<IReadOnlyList<SagaStageRecord>> ListCompletedAsync(long remesa, CancellationToken ct)
    {
        var dir = Path.Combine(_root, "state");
        if (!Directory.Exists(dir))
        {
            return Task.FromResult<IReadOnlyList<SagaStageRecord>>([]);
        }

        var items = Directory.GetFiles(dir, $"{remesa}-*.json")
            .Select(path => JsonSerializer.Deserialize<SagaStageRecord>(File.ReadAllText(path), Json))
            .Where(item => item is not null)
            .Cast<SagaStageRecord>()
            .ToArray();
        return Task.FromResult<IReadOnlyList<SagaStageRecord>>(items);
    }

    private string StagePath(long remesa, string etapa) => Path.Combine(_root, "state", $"{remesa}-{etapa}.json");

    private static string ResolveRoot()
    {
        var configured = Environment.GetEnvironmentVariable("SAGA_DATA_PATH");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return Path.IsPathRooted(configured)
                ? configured
                : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, configured));
        }

        return Path.Combine(AppContext.BaseDirectory, "saga-data");
    }
}
