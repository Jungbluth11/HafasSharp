# Search for lines

Use `LinesAsync` to look up a transit line. Check `client.Profile.SupportsLines` first, since line search availability varies by profile.

```csharp
if (client.Profile.SupportsLines)
{
    var result = await client.LinesAsync("S1", cancellationToken: cancellationToken);

    if (result is JsonObject response && response["lines"] is JsonArray lines)
    {
        foreach (var line in lines)
            Console.WriteLine($"{line?["id"]} {line?["name"]}");
    }
}
```

A line can include `directions` and `trips` when the provider supplies them. A response without a line list returns an empty array. A line's ID can be used as `lineId` for a [station board](departures.md) query.

## Options

| Method | Result | Options |
| --- | --- | --- |
| `LinesAsync(string query, ...)` | `{ lines, realtimeDataUpdatedAt }`, or an empty array when the endpoint omits the line list | `linesOfStops` (false) for nested trip locations. |
