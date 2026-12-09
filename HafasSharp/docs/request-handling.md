# Pace requests and handle failures

Create one `Throttle` for operations that share a request budget. Wrap each attempt with that limiter if you're also using `Retry.ExecuteAsync`.

```csharp
var throttle = new Throttle(limit: 2, interval: TimeSpan.FromSeconds(1));

var locations = await Retry.ExecuteAsync(
    token => throttle.RunAsync(
        attemptToken => client.LocationsAsync(
            "Berlin Hbf", cancellationToken: attemptToken),
        token),
    retries: 2,
    minimumDelay: TimeSpan.FromSeconds(1),
    factor: 2,
    cancellationToken: cancellationToken);
```

The helper defaults are three retries with a five-second initial delay and a backoff factor of three. `Throttle` defaults to five starts per second. With the settings in the example, eligible failures are retried after one second and then two seconds, subject to the rate limiter. The limiter counts starts in a rolling interval. The caller's cancellation token also cancels waits for a slot and backoff delays.

When catching `HafasSharp.Lib.HafasException`, use `HafasCode` and `HafasResponseId` to identify the response. HAFAS protocol failures can also use typed subclasses such as `HafasAccessDeniedException`, `HafasInvalidRequestException`, `HafasNotFoundException`, and `HafasServerException`. Inspect `HafasMessage`, `HafasDescription`, `IsCausedByServer`, and `ShouldRetry` for the diagnostic details. `Retry.ExecuteAsync` lets HAFAS protocol errors, cancellation, argument errors, and DNS name-resolution failures propagate. An unsupported profile capability can produce `NotSupportedException`, so check the corresponding flag before calling an optional method.

To observe requests and responses, supply an `HttpClient` with a custom message handler. To modify requests, use the profile or per-call hooks in [shared request options](API.md#shared-options-and-provider-configuration). Keep credentials and traveler information out of any logs.
