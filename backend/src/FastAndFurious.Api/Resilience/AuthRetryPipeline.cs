using FastAndFurious.Api.Configuration;
using FastAndFurious.Application.Abstractions;
using Polly;
using Polly.Retry;

namespace FastAndFurious.Api.Resilience;

/// <summary>Pipeline Polly para login, refresh y logout. Los topes salen de variables de entorno obligatorias.</summary>
public sealed class AuthRetryPipeline
{
    private readonly ResiliencePipeline _pipeline;
    private readonly IAuthAuditLog _audit;
    private readonly TimeProvider _timeProvider;

    /// <summary>Construye el pipeline con AUTH_RETRY_MAX_ATTEMPTS y AUTH_RETRY_BASE_DELAY_MS.</summary>
    public AuthRetryPipeline(IAuthAuditLog audit, TimeProvider timeProvider)
    {
        var maxAttempts = RequiredEnvironment.RequireInt("AUTH_RETRY_MAX_ATTEMPTS");
        var baseDelayMs = RequiredEnvironment.RequireInt("AUTH_RETRY_BASE_DELAY_MS");
        _audit = audit;
        _timeProvider = timeProvider;

        _pipeline = new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = Math.Max(0, maxAttempts - 1),
                Delay = TimeSpan.FromMilliseconds(baseDelayMs),
                BackoffType = DelayBackoffType.Exponential,
                ShouldHandle = new PredicateBuilder().Handle<Exception>(IsTransient),
                OnRetry = async args =>
                {
                    await _audit.WriteAsync(new AuthAuditEntry
                    {
                        TimestampUtc = _timeProvider.GetUtcNow().UtcDateTime,
                        EventType = "polly_retry",
                        Ip = "internal",
                        Detail = $"attempt={args.AttemptNumber + 1}"
                    }, args.Context.CancellationToken);
                }
            })
            .Build();
    }

    /// <summary>Ejecuta la acción reintentando solo fallos transitorios. No reintenta 401 ni 403.</summary>
    public Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct) =>
        _pipeline.ExecuteAsync(async token => await action(token), ct).AsTask();

    private static bool IsTransient(Exception ex) =>
        ex is TimeoutException
        || ex is HttpRequestException
        || ex.GetType().Name.Contains("SqlException", StringComparison.Ordinal)
        || (ex.InnerException is not null && IsTransient(ex.InnerException));
}
