# Find vehicle positions

Use `RadarAsync` with a bounding box in decimal degrees. Check `client.Profile.SupportsRadar` before querying.

```csharp
if (client.Profile.SupportsRadar)
{
    var result = await client.RadarAsync(
        north: 52.56, west: 13.32, south: 52.49, east: 13.45,
        durationSeconds: 30,
        frames: 3,
        cancellationToken: cancellationToken);

    if (result is JsonObject response && response["movements"] is JsonArray movements)
    {
        foreach (var movement in movements)
            Console.WriteLine(movement?["location"]);
    }
}
```

A movement can include `tripId`, `line`, `location`, `nextStopovers`, and position `frames` derived from the provider response. A response without a movement list returns an empty array. Use the same coordinates as numeric properties if you pass a bounding-box `JsonObject`.

## Options

| Method | Result | Options |
| --- | --- | --- |
| `RadarAsync(double north, double west, double south, double east, ...)` | `{ movements, realtimeDataUpdatedAt }`, or an empty array when the endpoint omits the movement list | `when` (current time), `durationSeconds` (30), `frames` (3), `results` (256), `journeyId`, `products`, `polylines` (true), `subStops` (true), `entrances` (true), `linesOfStops` (false), `remarks` (false) |
| `RadarAsync(JsonObject boundingBox, ...)` | Same as coordinate overload | The bounding box must contain numeric `north`, `west`, `south`, and `east`; accepts the same options. |
