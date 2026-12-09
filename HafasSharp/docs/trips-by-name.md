# Search for trips by name or number

Use `TripsByNameAsync` with a line name or a train number. You can also use its default wildcard query and add filters such as a station or operator.

```csharp
var result = await client.TripsByNameAsync(
    "ICE 100",
    onlyCurrentlyRunning: false,
    when: DateTimeOffset.Now,
    cancellationToken: cancellationToken);

if (result is JsonObject response && response["trips"] is JsonArray trips)
{
    foreach (var trip in trips)
        Console.WriteLine($"{trip?["id"]} {trip?["line"]?["name"]}");
}
```

`onlyCurrentlyRunning` defaults to `true`. Use `fromWhen` and `untilWhen` to set the search window. The result contains `trips` and `realtimeDataUpdatedAt`. A returned trip's `id` can be used to [look up trip details](trip.md).

## Options

| Method | Result | Options |
| --- | --- | --- |
| `TripsByNameAsync(string lineNameOrTripNumber = "*", ...)` | `{ trips, realtimeDataUpdatedAt }` | `onlyCurrentlyRunning` (true), `products`, `scheduledDays` (false), `when`, `fromWhen`, `untilWhen`, `currentlyStoppingAt`, `lineName`, `operatorNames`, `additionalFilters`, `linesOfStops` (false) |
