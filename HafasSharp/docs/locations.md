# Search for locations

Use `LocationsAsync` when you have a name and need a provider-specific station ID or a location object for route planning.

```csharp
var matches = await client.LocationsAsync(
    "Berlin Hauptbahnhof",
    results: 5,
    addresses: false,
    poi: false,
    cancellationToken: cancellationToken);

if (matches is JsonArray locations)
{
    foreach (var location in locations)
        Console.WriteLine($"{location?["id"]} {location?["name"]}");
}
```

The result is a JSON array. Search can include stops, addresses, and points of interest. Check each match's `type` when choosing an entry. For a known station ID, use [stop details](stop.md). For a coordinate, use [nearby search](nearby.md).

## Options

| Method | Result | Options |
| --- | --- | --- |
| `LocationsAsync(string query, ...)` | `JsonArray` of locations | `results` (5), `fuzzy` (true), `stops` (true), `addresses` (true), `poi` (true), `subStops` (true), `entrances` (true), `linesOfStops` (false) |
