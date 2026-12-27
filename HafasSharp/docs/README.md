# HafasSharp documentation

[API reference](API.md) · [Provider catalog](../P/readme.md)

The examples use a client configured with a built-in profile. From a project that references HafasSharp, start with these imports and select the profile for your endpoint.

```csharp
using System;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using HafasSharp;
using HafasSharp.P;

using var client = new HafasClient(
    ProviderProfiles.Create("db"),
    userAgent: "MyTransitApp/1.0 (contact@example.org)");

CancellationToken cancellationToken = CancellationToken.None;
```

Use station IDs returned by the same provider profile. The examples below use DB station IDs where they are known in advance. Feature availability and returned data depend on the selected endpoint.

## Find places and check a station board

- [Location search](locations.md)
- [Stop details](stop.md)
- [Nearby stops and points of interest](nearby.md)
- [Departures](departures.md) and [arrivals](arrivals.md)

## Plan and follow a journey

- [Journey search and pagination](journeys.md)
- [Refresh a journey](refresh-journey.md)
- [Trip details](trip.md)
- [Continue from a trip](journeys-from-trip.md)
- [Find reachable stations](reachable-from.md)

## Explore the network

- [Line search](lines.md) and [trip search by name or number](trips-by-name.md)
- [Service notices](remarks.md)
- [Vehicle positions](radar.md)
- [Server info](server-info.md)

## Configure and develop

- [Request pacing, retries, and error handling](request-handling.md)
- [Writing a provider profile](writing-a-profile.md)
- [HAFAS mgate requests](hafas-mgate-api.md)
- [Running tests](tests.md)

The guide topics follow the [hafas-client documentation](https://github.com/public-transport/hafas-client/tree/main/docs).
