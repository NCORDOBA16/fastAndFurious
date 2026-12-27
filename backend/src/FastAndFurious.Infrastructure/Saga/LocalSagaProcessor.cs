using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace FastAndFurious.Infrastructure.Saga;

/// <summary>
/// Coreografía local de demostración: PDF stub → DIAN stub → notificación stub.
/// Idempotencia por remesa + etapa. Tras agotar reintentos escribe DLQ.
/// </summary>
public sealed class LocalSagaProcessor
{
    private readonly ISagaStore _store;
    private readonly ILogger<LocalSagaProcessor> _logger;
    private readonly int _maxAttempts;

    public LocalSagaProcessor(ISagaStore store, ILogger<LocalSagaProcessor> logger)
    {
        _store = store;
        _logger = logger;
        _maxAttempts = ReadMaxAttempts();
    }

    public async Task ProcessAsync(SagaWorkItem item, CancellationToken ct)
    {
        await RunStageAsync(item, SagaStages.Auditoria, () =>
        {
            _logger.LogInformation("Saga auditoria remesa {Remesa}", item.Remesa);
            return Task.FromResult("audit-ok");
        }, ct);

        var pdfOk = await RunStageAsync(item, SagaStages.Pdf, async () =>
        {
            await _store.WritePdfAsync(item.Remesa, MinimalPdfStub.Create(item.Remesa), ct);
            Publish("pdf-generado", item.Remesa);
            return $"pdf:{item.Remesa}";
        }, ct);

        if (!pdfOk)
        {
            return;
        }

        var dianOk = await RunStageAsync(item, SagaStages.Dian, () =>
        {
            Publish("factura-validada", item.Remesa);
            return Task.FromResult("dian-stub-ok");
        }, ct);

        if (!dianOk)
        {
            return;
        }

        await RunStageAsync(item, SagaStages.Notificacion, () =>
        {
            _logger.LogInformation("Saga notificacion stub remesa {Remesa}", item.Remesa);
            Publish("notificacion-enviada", item.Remesa);
            return Task.FromResult("notify-stub-ok");
        }, ct);
    }

    private async Task<bool> RunStageAsync(SagaWorkItem item, string etapa, Func<Task<string>> action, CancellationToken ct)
    {
        if (await _store.HasCompletedAsync(item.Remesa, etapa, ct))
        {
            _logger.LogInformation("Saga etapa {Etapa} remesa {Remesa} ya completada; se omite el reintento.", etapa, item.Remesa);
            return true;
        }

        Exception? last = null;
        for (var attempt = 1; attempt <= _maxAttempts; attempt++)
        {
            try
            {
                MaybeForceFailure(etapa);
                var detail = await action();
                await _store.MarkCompletedAsync(item.Remesa, etapa, detail, ct);
                return true;
            }
            catch (Exception ex) when (attempt < _maxAttempts)
            {
                last = ex;
                _logger.LogWarning(ex, "Saga etapa {Etapa} remesa {Remesa} falló (intento {Attempt}/{Max}).", etapa, item.Remesa, attempt, _maxAttempts);
                await Task.Delay(TimeSpan.FromMilliseconds(50 * attempt), ct);
            }
            catch (Exception ex)
            {
                last = ex;
            }
        }

        await _store.WriteDeadLetterAsync(item.Remesa, etapa, last?.Message ?? "error", _maxAttempts, ct);
        _logger.LogError(last, "Saga etapa {Etapa} remesa {Remesa} enviada a DLQ.", etapa, item.Remesa);
        return false;
    }

    private static void MaybeForceFailure(string etapa)
    {
        var forced = Environment.GetEnvironmentVariable("SAGA_FORCE_FAIL_STAGE");
        if (!string.IsNullOrWhiteSpace(forced) && forced.Equals(etapa, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Fallo forzado de la etapa {etapa}.");
        }
    }

    private static void Publish(string eventType, long remesa)
    {
        Console.WriteLine(JsonSerializer.Serialize(new { eventType, remesa, adapter = "local-saga" }));
    }

    private static int ReadMaxAttempts()
    {
        var raw = Environment.GetEnvironmentVariable("SAGA_MAX_ATTEMPTS");
        return int.TryParse(raw, out var value) && value > 0 ? value : 3;
    }
}
