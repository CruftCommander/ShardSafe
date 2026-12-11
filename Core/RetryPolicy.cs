using Microsoft.Extensions.Logging;
using ShardSafe.Config;
using ShardSafe.Core.Interfaces;

namespace ShardSafe.Core;

/// <summary>
/// Implements retry policy with exponential backoff and jitter.
/// </summary>
public class RetryPolicy : IRetryPolicy
{
    private readonly RetrySettings _settings;
    private readonly ILogger<RetryPolicy> _logger;
    private readonly Random _random = new();

    public RetryPolicy(RetrySettings settings, ILogger<RetryPolicy> logger)
    {
        _settings = settings;
        _logger = logger;
    }

    public async Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken = default)
    {
        int attempt = 0;
        Exception? lastException = null;

        while (attempt <= _settings.MaxRetries)
        {
            try
            {
                return await operation();
            }
            catch (Exception ex)
            {
                lastException = ex;

                if (!IsTransientException(ex) || attempt >= _settings.MaxRetries)
                {
                    throw;
                }

                attempt++;
                var delay = CalculateDelay(attempt);
                _logger.LogWarning(ex, "Transient error on attempt {Attempt}, retrying in {Delay}ms", attempt, delay);

                await Task.Delay(delay, cancellationToken);
            }
        }

        throw new InvalidOperationException("Max retries exceeded", lastException);
    }

    public T ExecuteWithRetry<T>(Func<T> operation)
    {
        int attempt = 0;
        Exception? lastException = null;

        while (attempt <= _settings.MaxRetries)
        {
            try
            {
                return operation();
            }
            catch (Exception ex)
            {
                lastException = ex;

                if (!IsTransientException(ex) || attempt >= _settings.MaxRetries)
                {
                    throw;
                }

                attempt++;
                var delay = CalculateDelay(attempt);
                _logger.LogWarning(ex, "Transient error on attempt {Attempt}, retrying in {Delay}ms", attempt, delay);

                Thread.Sleep(delay);
            }
        }

        throw new InvalidOperationException("Max retries exceeded", lastException);
    }

    public bool IsTransientException(Exception ex)
    {
        return ex switch
        {
            IOException ioEx when IsTransientIOException(ioEx) => true,
            UnauthorizedAccessException => true,
            System.Net.Sockets.SocketException => true,
            TimeoutException => true,
            _ => false
        };
    }

    private bool IsTransientIOException(IOException ex)
    {
        // Transient I/O errors (sharing violations, network timeouts, etc.)
        // Check error codes
        var errorCode = (int)(ex.HResult & 0xFFFF);
        if (errorCode == 5 || errorCode == 0x45D || errorCode == 0x1E || errorCode == 0x79 || errorCode == 0x16)
        {
            return true;
        }

        // Check error messages for transient patterns
        return ex.Message.Contains("The process cannot access", StringComparison.OrdinalIgnoreCase) ||
               ex.Message.Contains("sharing violation", StringComparison.OrdinalIgnoreCase) ||
               ex.Message.Contains("network", StringComparison.OrdinalIgnoreCase) ||
               ex.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase);
    }

    private int CalculateDelay(int attempt)
    {
        // Exponential backoff: BaseDelayMs * 2^(attempt-1)
        var exponentialDelay = _settings.BaseDelayMs * Math.Pow(2, attempt - 1);

        // Apply jitter if enabled
        if (_settings.UseJitter)
        {
            var jitter = _random.NextDouble() * 0.3; // Up to 30% jitter
            exponentialDelay = exponentialDelay * (1.0 + jitter);
        }

        // Cap at MaxDelayMs
        var delay = (int)Math.Min(exponentialDelay, _settings.MaxDelayMs);

        return delay;
    }
}

