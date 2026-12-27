using FastAndFurious.Application.Abstractions;

namespace FastAndFurious.Infrastructure.Readiness;

public sealed class ReadinessState : IReadinessState
{
    private readonly object _gate = new();
    private bool _isReady;
    private string? _failureReason;

    public bool IsReady
    {
        get { lock (_gate) return _isReady; }
    }

    public string? FailureReason
    {
        get { lock (_gate) return _failureReason; }
    }

    public void MarkReady()
    {
        lock (_gate)
        {
            _isReady = true;
            _failureReason = null;
        }
    }

    public void MarkFailed(string reason)
    {
        lock (_gate)
        {
            _isReady = false;
            _failureReason = reason;
        }
    }
}
