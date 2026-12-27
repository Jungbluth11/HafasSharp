# API reference

See the [documentation index](README.md) for C# examples by method.

This document covers the public client API. All endpoint methods are asynchronous, accept a `CancellationToken`, and return `Task<JsonNode?>`. Each method page lists its inputs, options, and expected result shape.

## Create a client

```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.Db;

using var client = new Hafas(
    Db.CreateProfile(),
    userAgent: "MyTransitApp/1.0 (contact@example.org)");
```

The constructor is `HafasClient(HafasProfile profile, string userAgent, HttpClient? httpClient = null)`. Pass an `HttpClient` when you need to supply a custom handler, proxy, or lifetime. The client disposes only an `HttpClient` it created itself.

Provider profiles are available from the `CreateProfile()` method in each `HafasSharp.P.*` provider namespace. `HafasSharp.P.ProviderProfiles.Names` lists the catalog, and `HafasSharp.P.ProviderProfiles.Create(name)` creates one by name.

Station arguments accept either an ID string or, where noted, a parsed location `JsonObject` with `type` equal to `station` or `stop`. Station IDs for the DB profile must be numeric IBNR identifiers.

## Endpoints

### Locations and stop details

- [`LocationsAsync`](locations.md)
- [`StopAsync`](stop.md)
- [`NearbyAsync`](nearby.md)

### Station boards

- [`DeparturesAsync`](departures.md)
- [`ArrivalsAsync`](arrivals.md)

### Journeys

- [`JourneysAsync`](journeys.md)

### Continue from a trip

- [`JourneysFromTripAsync`](journeys-from-trip.md)

### Trip details and refresh

- [`TripAsync`](trip.md)
- [`RefreshJourneyAsync`](refresh-journey.md)

### Lines and trip-name search

- [`LinesAsync`](lines.md)
- [`TripsByNameAsync`](trips-by-name.md)

### Remarks, radar, reachable area, server info

- [`RemarksAsync`](remarks.md)
- [`RadarAsync`](radar.md)
- [`ReachableFromAsync`](reachable-from.md)
- [`ServerInfoAsync`](server-info.md)

Provider profiles can disable remarks, lines, radar, trip details, refresh, journeys from trip, or reachable-area searches. Unsupported calls throw `NotSupportedException`.

## Provider-specific behavior

The provider profiles and their custom hooks were compared with the corresponding `p/*/index.js` implementations in `hafas-client-js`. Providers without a listed override use the shared mgate request and response parsers. The following provider-specific behavior is implemented in C#:

| Provider | Custom behavior |
| --- | --- |
| BVG | Adds DHID identifiers to locations, normalizes Ringbahn line names, and parses occupancy for board entries, stopovers, and journey trips. |
| DB | Uses DB-specific station IDs and request/query formatting, supports DB routing and fare options, and parses DB location metadata, fares, load factors, line names, and coded hints. |
| KVB | Uses the provider's embedded CA certificates when establishing TLS connections. |
| Nah.SH | Normalizes location IDs and empty line data, parses fares, and removes empty movement stopovers. |
| ÖBB | Handles provider-specific POI locations and removes empty movement stopovers/frames. |
| PKP | Sends the provider-specific Android User-Agent and trims surrounding hyphens from location names. |
| Saarfahrplan | Removes empty movement stops. |
| SNCB | Removes the provider's trailing trip number from line names. |
| VBB | Adds DHID identifiers, normalizes bus/tram line names and Ringbahn departures, and parses fare groups. |

Shared movement parsing applies the provider-specific empty-stop filtering for Nah.SH, ÖBB, and Saarfahrplan. The BVG occupancy hooks are applied at the corresponding board, journey, and trip parsing points.

### Raw mgate requests

See [HAFAS mgate requests](hafas-mgate-api.md) for `SendAsync` and its request options.

## Shared options and provider configuration

Every endpoint accepts an optional `HafasRequestOptions requestOptions`. Existing calls keep their parameter positions; the additive `linesOfStops` option (and radar's `remarks` option) follows `requestOptions` on the affected methods.

| Property | Behavior |
| --- | --- |
| `Language` | Overrides the profile language for this call. |
| `RoutingMode` | Overrides the DB profile routing mode for this call. |
| `TransformRequestBody` | Replaces or edits the complete mgate JSON body before serialization. |
| `TransformRequest` | Edits the `HttpRequestMessage` after default headers and body are set. |

The same transform delegates on `HafasProfile` run for every call using that profile. The per-call delegates run after profile delegates. Both receive a `HafasRequestContext` (`Profile`, `Method`, `Options`). Returning null from a body transform throws `InvalidOperationException`.

`HafasProfile` contains endpoint and protocol configuration (`Endpoint`, `Language`, `TimeZoneId`, `Locale`, `Client`, `Authentication`, `Extension`, `ProtocolVersion`, checksum/MIC-MAC settings and `Salt`) as well as provider capabilities and product definitions. Provider profiles should normally be created by `ProviderProfiles` rather than assembled from scratch.

`HafasProduct` contains `Id`, `Bitmasks`, `IsDefault`, and optional `Mode`, `Name`, and `ShortName`. The `products` endpoint option is an `IReadOnlyDictionary<string, bool>`; omitted IDs use the profile defaults, and unknown IDs are rejected.

## DB options

Pass `HafasSharp.P.Db.JourneyOptions` to journey search, trip continuation, or refresh when using the DB profile.

| Property | Description |
| --- | --- |
| `RoutingMode` | One of `RoutingModes` (`Realtime`, `Hybrid`, `Full`, `Infos`, `Off`, `ServerDefault`); defaults to realtime. |
| `Bike` | Add the DB bicycle-transport filter. |
| `FirstClass` | Select first class; otherwise second class is used. |
| `Age` / `AgeGroup` | Traveler age or group; mutually exclusive. Age groups are `Agegroup.Baby`, `Child`, `Young`, `Adult`, and `Senior`. |
| `LoyaltyCardId` | HAFAS DB loyalty-card code; `LoyaltyCards.Format` maps card details to a code and `LoyaltyCards.Parse` maps a code back. |
| `Tickets` | Request fare/ticket details. |
| `GenerateUnreliableTicketUrls` | Add best-effort DB ticket selection URLs when response metadata allows. |

## Errors and helper utilities

See [request handling](request-handling.md) for the exception types, retries, and rate limiting.

Public helper modules are grouped under `HafasSharp.Format`, `HafasSharp.Parse`, and `HafasSharp.Lib`. They expose request formatters, date/time and JSON parsers, product filtering, polyline decoding, common-reference resolution, response parsing, profile validation, and journey slicing. Provider-specific helpers are under `HafasSharp.P.*`.
