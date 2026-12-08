namespace HafasSharp;

/// <summary>Creates a rate limiter for operation starts.</summary>
public sealed class Throttle
{
    private readonly Queue<long> _starts = new();
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly TimeSpan _interval;
    private readonly int _limit;

    /// <summary>Creates a rate limiter for operation starts.</summary>
    /// <param name="limit">The maximum number of starts during each interval.</param>
    /// <param name="interval">The positive rolling interval, which defaults to one second.</param>
    public Throttle(int limit = 5, TimeSpan? interval = null)
    {
        if (limit <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(limit));
        }

        _limit = limit;
        _interval = interval ?? TimeSpan.FromSeconds(1);

        if (_interval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(interval));
        }
    }

    /// <summary>Waits for a rate-limit slot before starting the operation.</summary>
    /// <typeparam name="T">The operation's result type.</typeparam>
    /// <param name="operation">The operation to start once a slot is available.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <returns>The result of the operation.</returns>
    public async Task<T> RunAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        await WaitForSlotAsync(cancellationToken).ConfigureAwait(false);

        return await operation(cancellationToken).ConfigureAwait(false);
    }

    private async Task WaitForSlotAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            TimeSpan wait;

            try
            {
                long now = Environment.TickCount64;
                long cutoff = now - (long)_interval.TotalMilliseconds;

                while (_starts.Count > 0 && _starts.Peek() <= cutoff)
                {
                    _starts.Dequeue();
                }

                if (_starts.Count < _limit)
                {
                    _starts.Enqueue(now);

                    return;
                }

                wait = TimeSpan.FromMilliseconds(Math.Max(1, _starts.Peek() + _interval.TotalMilliseconds - now));
            }
            finally
            {
                _gate.Release();
            }

            await Task.Delay(wait, cancellationToken).ConfigureAwait(false);
        }
    }
}