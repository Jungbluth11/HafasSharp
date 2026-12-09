# Refresh a journey

Keep the `refreshToken` from the journey the traveler selected. Pass it to `RefreshJourneyAsync` on the same provider profile to reconstruct that journey with the data currently available to the endpoint.

```csharp
var page = await client.JourneysAsync("8011160", "8000261",
    results: 1, cancellationToken: cancellationToken);

if (page is JsonObject result &&
    result["journeys"] is JsonArray { Count: > 0 } journeys &&
    journeys[0]?["refreshToken"]?.GetValue<string>() is { Length: > 0 } refreshToken)
{
    var refreshed = await client.RefreshJourneyAsync(
        refreshToken,
        stopovers: true,
        cancellationToken: cancellationToken);

    Console.WriteLine(refreshed?["journey"]);
}
```

The result contains `journey` and `realtimeDataUpdatedAt`. Check `client.Profile.SupportsRefreshJourney` before exposing this action.

## Options

| Method | Result | Options |
| --- | --- | --- |
| `RefreshJourneyAsync(string contextToken, ...)` | `{ journey, realtimeDataUpdatedAt }` | `stopovers` (false), `polylines` (false), `tickets` (false), `scheduledDays` (false), `remarks` (true), `subStops` (true), `entrances` (true), `linesOfStops` (false), DB-only `dbOptions` |

See [DB routing and fare options](API.md#db-options) for `dbOptions`.
