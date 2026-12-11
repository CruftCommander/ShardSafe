namespace ShardSafe.Core.Interfaces;

/// <summary>
/// Defines retry policy for transient errors.
/// </summary>
public interface IRetryPolicy
{
    /// <summary>
    /// Execute operation with retry policy.
    /// </summary>
    /// <param name="operation">Operation to execute</param>
    /// <param name="cancellationToken">Cancellation token</param>
    Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken = default);

    /// <summary>
    /// Execute operation with retry policy (synchronous version).
    /// </summary>
    /// <param name="operation">Operation to execute</param>
    T ExecuteWithRetry<T>(Func<T> operation);

    /// <summary>
    /// Check if an exception is transient and should be retried.
    /// </summary>
    bool IsTransientException(Exception ex);
}

