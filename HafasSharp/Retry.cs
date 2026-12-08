using System.Net.Sockets;
using HafasSharp.Lib;

namespace HafasSharp;

/// <summary>Provides retry with exponential backoff for asynchronous operations.</summary>
public static class Retry
{
    /// <summary>Runs an operation again after transient failures using exponential backoff.</summary>
    /// <typeparam name="T">The operation's result type.</typeparam>
    /// <param name="operation">The operation to invoke for each attempt.</param>
    /// <param name="retries">The number of retries after the initial attempt.</param>
    /// <param name="minimumDelay">The initial delay, which defaults to five seconds.</param>
    /// <param name="factor">The multiplier for subsequent delays. Use a value of at least one.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>The result of the successful attempt.</returns>
    public static async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> operation, int retries = 3,
        TimeSpan? minimumDelay = null, double factor = 3, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        if (retries < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(retries));
        }

        if (factor < 1 || double.IsNaN(factor))
        {
            throw new ArgumentOutOfRangeException(nameof(factor));
        }

        TimeSpan delay = minimumDelay ?? TimeSpan.FromSeconds(5);

        if (delay < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumDelay));
        }

        for (int attempt = 0;; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                return await operation(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (attempt < retries && IsTransient(exception))
            {
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
                double nextMs = Math.Min(delay.TotalMilliseconds * factor, TimeSpan.FromHours(1).TotalMilliseconds);
                delay = TimeSpan.FromMilliseconds(nextMs);
            }
        }
    }

    private static bool IsTransient(Exception exception)
    {
        if (exception is HafasException or OperationCanceledException or ArgumentException)
        {
            return false;
        }

        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is HttpRequestException {HttpRequestError: HttpRequestError.NameResolutionError})
            {
                return false;
            }

            if (current is SocketException {SocketErrorCode: SocketError.HostNotFound})
            {
                return false;
            }
        }

        return true;
    }
}