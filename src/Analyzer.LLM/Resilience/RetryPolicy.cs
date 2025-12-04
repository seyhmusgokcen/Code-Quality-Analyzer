using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Analyzer.LLM.Resilience;

public class RetryPolicy
{
    private readonly int _maxRetries;
    private readonly TimeSpan _baseDelay;
    private readonly double _backoffMultiplier;

    public RetryPolicy(int maxRetries = 3, TimeSpan? baseDelay = null, double backoffMultiplier = 2.0)
    {
        _maxRetries = maxRetries;
        _baseDelay = baseDelay ?? TimeSpan.FromSeconds(1);
        _backoffMultiplier = backoffMultiplier;
    }

    public async Task<T> ExecuteAsync<T>(
        Func<Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        Exception? lastException = null;

        for (int attempt = 0; attempt < _maxRetries; attempt++)
        {
            try
            {
                return await action();
            }
            catch (HttpRequestException ex)
            {
                lastException = ex;

                if (attempt < _maxRetries - 1)
                {
                    var delay = CalculateDelay(attempt);
                    await Task.Delay(delay, cancellationToken);
                }
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                // Timeout, not user cancellation
                lastException = ex;

                if (attempt < _maxRetries - 1)
                {
                    var delay = CalculateDelay(attempt);
                    await Task.Delay(delay, cancellationToken);
                }
            }
        }

        throw new InvalidOperationException($"Operation failed after {_maxRetries} attempts", lastException);
    }

    private TimeSpan CalculateDelay(int attempt)
    {
        var delay = _baseDelay.TotalMilliseconds * Math.Pow(_backoffMultiplier, attempt);
        var jitter = Random.Shared.NextDouble() * 0.1 * delay; // Add 10% jitter
        return TimeSpan.FromMilliseconds(delay + jitter);
    }
}