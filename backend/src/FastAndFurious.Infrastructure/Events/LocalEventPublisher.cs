using System.Text.Json;
using FastAndFurious.Application.Abstractions;
using FastAndFurious.Infrastructure.Saga;
using Microsoft.Extensions.Logging;

namespace FastAndFurious.Infrastructure.Events;

/// <summary>
/// Adaptador local del bus. Publica venta-registrada en stdout (JSON Lines)
/// y encola la coreografía PDF → DIAN stub → notificación sin bloquear la venta.
/// Cuando exista Service Bus, sustituir por el adaptador Azure.
/// </summary>
public sealed class LocalEventPublisher : IEventPublisher
{
    private readonly ILogger<LocalEventPublisher> _logger;
    private readonly LocalSagaQueue _queue;

    public LocalEventPublisher(ILogger<LocalEventPublisher> logger, LocalSagaQueue queue)
    {
        _logger = logger;
        _queue = queue;
    }

    public async Task PublishVentaRegistradaAsync(VentaRegistradaEvent payload, CancellationToken ct)
    {
        var line = JsonSerializer.Serialize(new
        {
            eventType = "venta-registrada",
            payload.VentaId,
            remesa = payload.RemittanceNumber,
            payload.SoldAtUtc,
            adapter = "local"
        });
        Console.WriteLine(line);
        _logger.LogInformation("Publicado venta-registrada remesa {Remesa} por adaptador local.", payload.RemittanceNumber);
        await _queue.EnqueueAsync(new SagaWorkItem
        {
            VentaId = payload.VentaId,
            Remesa = payload.RemittanceNumber,
            SoldAtUtc = payload.SoldAtUtc
        }, ct);
    }
}
