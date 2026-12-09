# Find reachable stations

Use `ReachableFromAsync` to find destinations within a travel time and transfer limit. Check `client.Profile.SupportsReachableFrom` when selecting a profile for this query.

```csharp
if (client.Profile.SupportsReachableFrom)
{
    var result = await client.ReachableFromAsync(
        "8011160",
        maxDurationMinutes: 30,
        maxTransfers: 1,
        cancellationToken: cancellationToken);

    Console.WriteLine(result?["reachable"]);
}
```

The `reachable` array groups results by `duration` in ascending order. Each group contains its `stations`. You can also pass a location object for the starting point.

## Options

| Method | Result | Options |
| --- | --- | --- |
| `ReachableFromAsync(string stationId, ...)` or `ReachableFromAsync(JsonObject address, ...)` | `{ reachable, realtimeDataUpdatedAt }` | `when` (current time), `maxDurationMinutes` (20; null means unlimited), `maxTransfers` (5), `products`, `polylines` (false), `subStops` (true), `entrances` (true), `linesOfStops` (false) |

Starting locations may be stops, stations, addresses, or points of interest, as for [journey search](journeys.md#options).
