# Plan a journey

Use `JourneysAsync(string fromStationId, string toStationId, ...)` or `JourneysAsync(JsonObject from, JsonObject to, ...)`. The location-object overload supports stops, addresses, and points of interest.

```csharp
var page = await client.JourneysAsync(
    "8011160", "8000261", // Berlin Hbf to München Hbf
    departure: DateTimeOffset.Now,
    results: 3,
    stopovers: true,
    cancellationToken: cancellationToken);

if (page is JsonObject result && result["journeys"] is JsonArray journeys)
{
    foreach (var journey in journeys)
        Console.WriteLine(journey?["legs"]);
}
```

The response contains `journeys`, `earlierRef`, `laterRef`, and `realtimeDataUpdatedAt`. Set `arriveBy: true` to treat `departure` as the arrival deadline when the profile supports that search. Use `viaStationId` with station IDs or `via` with the location-object overload to add an intermediate stop.

## Request another page

The response can contain `earlierRef` and `laterRef`. Pass the selected reference as `contextToken` with the same endpoints and search options. Omit the original time and `arriveBy` when sending a page token.

```csharp
if (page is JsonObject firstPage &&
    firstPage["laterRef"]?.GetValue<string>() is { Length: > 0 } laterRef)
{
    var later = await client.JourneysAsync(
        "8011160", "8000261",
        results: 3,
        stopovers: true,
        contextToken: laterRef,
        cancellationToken: cancellationToken);

    Console.WriteLine(later);
}
```

Treat page tokens as opaque. An endpoint response without a journey list can produce an empty JSON array. A journey's own `refreshToken` is used to [refresh that journey](refresh-journey.md).

## Options

| Option | Default | Description |
| --- | --- | --- |
| `departure` | current time | Search departure time. |
| `arriveBy` | false | Search arriving by `departure`; unsupported by some providers. |
| `transfers` | -1 | Maximum changes (`-1` leaves the endpoint default). |
| `transferTimeMinutes` | 0 | Minimum transfer time. |
| `results` | unlimited | Maximum journeys. |
| `contextToken` | null | Earlier/later result context; cannot be combined with `departure` or `arriveBy`. |
| `viaStationId` / `via` | null | Optional intermediate station or location. |
| `stopovers` | false | Include stopovers on journey legs. |
| `polylines` | false | Request and parse leg geometry. |
| `products` | profile defaults | Product selection dictionary. |
| `walkingSpeed` | `normal` | `slow`, `normal`, or `fast`; used by supporting profiles. |
| `accessibility` | `none` | Accessibility filter, such as `partial` or `complete`. |
| `bike` | false | Request bicycle-friendly journeys. |
| `startWithWalking` | true | Allow walking at the start of the journey. |
| `tickets` | false | Request fare/ticket data. |
| `scheduledDays` | false | Parse scheduled service days. |
| `remarks` | true | Parse journey remarks. |
| `subStops`, `entrances` | true | Parse detailed station locations. |
| `linesOfStops` | false | Include lines serving parsed stops and stations. |
| `dbOptions` | null | DB-only routing and fare options; see [DB options](API.md#db-options). |

The location-object overload accepts stations and stops as well as parsed address or point-of-interest objects with `type`, `id`, `name` or `address`, coordinates, and `poi` as applicable.
