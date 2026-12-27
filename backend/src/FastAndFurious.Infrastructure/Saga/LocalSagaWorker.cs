using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FastAndFurious.Infrastructure.Saga;

public sealed class LocalSagaWorker : BackgroundService
{
    private readonly LocalSagaQueue _queue;
    private readonly LocalSagaProcessor _processor;
    private readonly ILogger<LocalSagaWorker> _logger;

    public LocalSagaWorker(LocalSagaQueue queue, LocalSagaProcessor processor, ILogger<LocalSagaWorker> logger)
    {
        _queue = queue;
        _processor = processor;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var item in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await _processor.ProcessAsync(item, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "La coreografía local falló para la remesa {Remesa}.", item.Remesa);
            }
        }
    }
}
