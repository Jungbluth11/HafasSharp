# Continue a journey from a trip

Use `JourneysFromTripAsync` to plan onward travel for a passenger already on a vehicle. Supply that vehicle's `tripId`, a stop the passenger has already departed, and the final destination.

```csharp
async Task<JsonNode?> PlanOnwardAsync(
    string tripId, string previousStopId, DateTimeOffset previousDeparture, string destinationId)
{
    return await client.JourneysFromTripAsync(
        tripId, previousStopId, previousDeparture, destinationId,
        stopovers: true, cancellationToken: cancellationToken);
}
```

The previous departure must be in the past. The object overload accepts a parsed stopover with a stop ID and a `departure` or `plannedDeparture` timestamp, plus a destination location object.

Check `client.Profile.SupportsJourneysFromTrip` before calling this method. The response normally contains `journeys` and `realtimeDataUpdatedAt`. A response without a journey list returns an empty array.

## Options

`transferTimeMinutes` (0), `stopovers` (false), `tickets` (false), `polylines` (false), `products`, `accessibility` (`none`), `scheduledDays` (false), `remarks` (true), `subStops` (true), `entrances` (true), `linesOfStops` (false), and DB-only [`dbOptions`](API.md#db-options).
