using System.Text.Json;
using FastAndFurious.Application.Abstractions;

namespace FastAndFurious.Infrastructure.Logging;

public sealed class AuthAuditLog : IAuthAuditLog
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private readonly string _directory;

    public AuthAuditLog()
    {
        _directory = Path.Combine(AppContext.BaseDirectory, "auth-logs");
    }

    public async Task WriteAsync(AuthAuditEntry entry, CancellationToken ct)
    {
        var payload = JsonSerializer.Serialize(new
        {
            timestampUtc = entry.TimestampUtc,
            eventType = entry.EventType,
            ip = entry.Ip,
            userName = entry.UserName,
            detail = entry.Detail
        }, JsonOptions);

        Console.WriteLine(payload);

        try
        {
            Directory.CreateDirectory(_directory);
            var path = Path.Combine(_directory, $"{entry.TimestampUtc:yyyy-MM-dd}.txt");
            await File.AppendAllTextAsync(path, payload + Environment.NewLine, ct);
        }
        catch
        {
            // stdout ya recibió la línea; el archivo local es auxiliar hasta Blob.
        }
    }
}
