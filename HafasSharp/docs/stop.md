# Get stop details

Use `StopAsync` with a station ID or a station or stop object from a [location search](locations.md).

```csharp
var stop = await client.StopAsync(
    "8011160", // Berlin Hbf
    cancellationToken: cancellationToken,
    linesOfStops: true);

Console.WriteLine(stop?["name"]);
Console.WriteLine(stop?["location"]);
```

The result is a single parsed location. Station and stop results can have nested coordinates under `location`. The `subStops`, `entrances`, and `linesOfStops` options control which additional fields are parsed when the endpoint supplies the data.

## Options

| Method | Result | Options |
| --- | --- | --- |
| `StopAsync(string stopId, ...)` or `StopAsync(JsonObject stop, ...)` | One parsed location | `subStops` (true), `entrances` (true), `linesOfStops` (false) |
