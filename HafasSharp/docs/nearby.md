# Find nearby stops

Pass latitude and longitude in decimal degrees, in that order. Set `distanceMeters` to limit the radius and `results` to limit the number of matches.

```csharp
var nearby = await client.NearbyAsync(
    52.5251, 13.3694, // Berlin Hbf
    distanceMeters: 500,
    results: 5,
    cancellationToken: cancellationToken);

if (nearby is JsonArray locations)
{
    foreach (var location in locations)
        Console.WriteLine($"{location?["name"]}: {location?["distance"]} m");
}
```

The result is a JSON array with a `distance` field where the provider supplies one. You can also pass a `JsonObject` with numeric `latitude` and `longitude` directly on the object, such as a parsed stop's nested `location`. Set `poi: true` to include points of interest.

## Options

| Method | Result | Options |
| --- | --- | --- |
| `NearbyAsync(double latitude, double longitude, ...)` or `NearbyAsync(JsonObject location, ...)` | `JsonArray` of locations, including `distance` where available | `distanceMeters` (unlimited), `results` (8), `stops` (true), `poi` (false), `subStops` (true), `entrances` (true), `linesOfStops` (false), `products` |
