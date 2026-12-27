using System.Threading.Channels;

namespace FastAndFurious.Infrastructure.Saga;

public sealed class LocalSagaQueue
{
    private readonly Channel<SagaWorkItem> _channel = Channel.CreateUnbounded<SagaWorkItem>(new UnboundedChannelOptions
    {
        SingleReader = true,
        SingleWriter = false
    });

    public ValueTask EnqueueAsync(SagaWorkItem item, CancellationToken ct) => _channel.Writer.WriteAsync(item, ct);

    public IAsyncEnumerable<SagaWorkItem> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}
