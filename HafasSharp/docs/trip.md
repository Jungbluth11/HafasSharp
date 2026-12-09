# Get trip details

A trip describes a single vehicle run. Read `tripId` from a station board entry or a public transport leg to look up that run.

```csharp
var board = await client.DeparturesAsync(
    "8011160", results: 5, cancellationToken: cancellationToken);

if (board is JsonObject result &&
    result["departures"] is JsonArray { Count: > 0 } departures &&
    departures[0]?["tripId"]?.GetValue<string>() is { Length: > 0 } tripId)
{
    var details = await client.TripAsync(
        tripId, polyline: true, cancellationToken: cancellationToken);

    Console.WriteLine(details?["trip"]?["stopovers"]);
}
```

The result contains `trip` and `realtimeDataUpdatedAt`. Stopovers are requested by default. Check `client.Profile.SupportsTripDetails` before offering the lookup.

## Options

| Method | Result | Options |
| --- | --- | --- |
| `TripAsync(string journeyId, ...)` | `{ trip, realtimeDataUpdatedAt }` | `polyline` (false), `scheduledDays` (false), `stopovers` (true), `remarks` (true), `subStops` (true), `entrances` (true), `linesOfStops` (false) |

Use [trip search by name or number](trips-by-name.md) if you need to find a trip ID.
