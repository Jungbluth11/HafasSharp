# Get station arrivals

Use `ArrivalsAsync` with a station ID or a parsed station or stop object. The search starts at `when` and covers `durationMinutes`. The response contains `arrivals` and `realtimeDataUpdatedAt`.

```csharp
var board = await client.ArrivalsAsync(
    "8011160", // Berlin Hbf
    when: DateTimeOffset.Now,
    durationMinutes: 30,
    results: 10,
    cancellationToken: cancellationToken);

if (board is JsonObject result && result["arrivals"] is JsonArray entries)
{
    foreach (var entry in entries)
        Console.WriteLine($"{entry?["when"] ?? entry?["plannedWhen"]} {entry?["line"]?["name"]}");
}
```

Each entry describes one arrival. `plannedWhen` and `plannedPlatform` carry the scheduled values. Check `cancelled` when displaying an entry, including when you fall back to the scheduled time. Pass `stopovers: true` to include `previousStopovers` when the endpoint supports board stopovers.

## Options

`ArrivalsAsync(string stationId, ...)` and `ArrivalsAsync(JsonObject station, ...)` share the [departure options](departures.md#options), including time, duration, line and direction filters, and DB load-factor class.

See [trip details](trip.md) to look up a board entry's `tripId`.
