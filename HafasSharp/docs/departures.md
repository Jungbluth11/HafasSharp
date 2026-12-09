# Get station departures

Use `DeparturesAsync(string stationId, ...)` or `DeparturesAsync(JsonObject station, ...)`. The search starts at `when` and covers `durationMinutes`. The response contains `departures` and `realtimeDataUpdatedAt`.

```csharp
var board = await client.DeparturesAsync(
    "8011160", // Berlin Hbf
    when: DateTimeOffset.Now,
    durationMinutes: 30,
    results: 10,
    cancellationToken: cancellationToken);

if (board is JsonObject result && result["departures"] is JsonArray entries)
{
    foreach (var entry in entries)
        Console.WriteLine($"{entry?["when"] ?? entry?["plannedWhen"]} {entry?["line"]?["name"]}");
}
```

Each entry describes one departure. `plannedWhen` and `plannedPlatform` carry the scheduled values. Check `cancelled` when displaying an entry, including when you fall back to the scheduled time. Pass `stopovers: true` to include `nextStopovers` when the endpoint supports board stopovers.

## Options

| Option | Default | Description |
| --- | --- | --- |
| `when` | current time | Board time as `DateTimeOffset`. |
| `durationMinutes` | 10 | Search window in minutes. |
| `results` | unlimited | Maximum number of board entries. |
| `remarks` | true | Parse remarks attached to entries. |
| `lineId` | null | Restrict the board by line ID. |
| `directionId` | null | Restrict by a destination station ID. |
| `includeRelatedStations` | true | Include equivalent/related stations when supported by the profile. |
| `stopovers` | false | Include previous/next stopovers when supported by the profile. |
| `products` | profile defaults | Product selection dictionary, keyed by product ID. |
| `subStops`, `entrances` | true | Parse station sub-stops and entrances. |
| `linesOfStops` | false | Include lines serving parsed stops. |
| `firstClass` | false | For DB profiles, select the first-class load factor. |

These options also apply to [arrivals](arrivals.md). See [trip details](trip.md) to look up a board entry's `tripId`.
