# API reference

This document covers the public client API. All endpoint methods are asynchronous, accept a `CancellationToken`, and return `Task<JsonNode?>`. The concrete JSON node shape depends on the endpoint and provider; this page lists the top-level result shape and the main options.

## Create a client

```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.Db;

using var client = new Hafas(
    Db.CreateProfile(),
    userAgent: "MyTransitApp contact@example.org");
```

The constructor is `HafasClient(HafasProfile profile, string userAgent, HttpClient? httpClient = null)`. Pass an `HttpClient` when you need to supply a custom handler, proxy, or lifetime. The client disposes only an `HttpClient` it created itself.

Provider profiles are available from the `CreateProfile()` method in each `HafasSharp.P.*` provider namespace. `HafasSharp.P.ProviderProfiles.Names` lists the catalog, and `HafasSharp.P.ProviderProfiles.Create(name)` creates one by name.

Station arguments accept either an ID string or, where noted, a parsed location `JsonObject` with `type` equal to `station` or `stop`. Station IDs for the DB profile must be numeric IBNR identifiers.

## Endpoints

### Locations and stop details

| Method | Result | Options |
| --- | --- | --- |
| `LocationsAsync(string query, ...)` | `JsonArray` of locations | `results` (5), `fuzzy` (true), `stops` (true), `addresses` (true), `poi` (true), `subStops` (true), `entrances` (true), `linesOfStops` (false) |
| `StopAsync(string stopId, ...)` or `StopAsync(JsonObject stop, ...)` | One parsed location | `subStops` (true), `entrances` (true), `linesOfStops` (false) |
| `NearbyAsync(double latitude, double longitude, ...)` or `NearbyAsync(JsonObject location, ...)` | `JsonArray` of locations, including `distance` where available | `distanceMeters` (unlimited), `results` (8), `stops` (true), `poi` (false), `subStops` (true), `entrances` (true), `linesOfStops` (false), `products` |

`JsonObject` location inputs for nearby searches must contain numeric `latitude` and `longitude`. Journey and reachable-area location inputs can be stations/stops, addresses, or points of interest; their object form follows the parser's location shape (`type`, `id`, `name`/`address`, coordinates, and `poi`).

### Station boards

`DeparturesAsync` and `ArrivalsAsync` each have overloads for `string stationId` and `JsonObject station`. They return an object with `departures` or `arrivals`, plus `realtimeDataUpdatedAt`.

| Option | Default | Description |
| --- | --- | --- |
| `when` | current time | Board time as `DateTimeOffset`. |
| `durationMinutes` | 10 | Search window in minutes. |
| `results` | unlimited | Maximum number of board entries. |
| `remarks` | true | Parse remarks attached to entries. |
| `lineId` | null | Restrict the board by line ID. |
| `directionId` | null | Restrict by a destination station ID. |
| `includeRelatedStations` | true | Include equivalent/related stations when supported by the profile. |
| `stopovers` | false | Include previous/next stopovers when supported by the profile. |
| `products` | profile defaults | Product selection dictionary, keyed by product ID. |
| `subStops`, `entrances` | true | Parse station sub-stops and entrances. |
| `linesOfStops` | false | Include lines serving parsed stops. |
| `firstClass` | false | For DB profiles, select the first-class load factor. |

### Journeys

`JourneysAsync` has a station-ID overload and a `JsonObject from, JsonObject to` overload. Both return `{ earlierRef, laterRef, journeys, realtimeDataUpdatedAt }`. If the service has no journey list, the result is an empty `JsonArray`.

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
| `dbOptions` | null | DB-only routing and fare options; see [DB options](#db-options). |

### Continue from a trip

`JourneysFromTripAsync` accepts either `(tripId, previousStopId, departureAtPreviousStop, destinationId, ...)` or `(tripId, JsonObject previousStopover, JsonObject destination, ...)`. It returns `{ journeys, realtimeDataUpdatedAt }`, or an empty array when no journey list is supplied.

Options: `transferTimeMinutes` (0), `stopovers` (false), `tickets` (false), `polylines` (false), `products`, `accessibility` (`none`), `scheduledDays` (false), `remarks` (true), `subStops` (true), `entrances` (true), `linesOfStops` (false), and DB-only `dbOptions`. The previous-stop departure must be in the past.

### Trip details and refresh

| Method | Result | Options |
| --- | --- | --- |
| `TripAsync(string journeyId, ...)` | `{ trip, realtimeDataUpdatedAt }` | `polyline` (false), `scheduledDays` (false), `stopovers` (true), `remarks` (true), `subStops` (true), `entrances` (true), `linesOfStops` (false) |
| `RefreshJourneyAsync(string contextToken, ...)` | `{ journey, realtimeDataUpdatedAt }` | `stopovers` (false), `polylines` (false), `tickets` (false), `scheduledDays` (false), `remarks` (true), `subStops` (true), `entrances` (true), `linesOfStops` (false), DB-only `dbOptions` |

These methods throw `NotSupportedException` when the selected profile does not support the endpoint.

### Lines and trip-name search

| Method | Result | Options |
| --- | --- | --- |
| `LinesAsync(string query, ...)` | `{ lines, realtimeDataUpdatedAt }` | `linesOfStops` (false) for nested trip locations. |
| `TripsByNameAsync(string lineNameOrTripNumber = "*", ...)` | `{ trips, realtimeDataUpdatedAt }` | `onlyCurrentlyRunning` (true), `products`, `scheduledDays` (false), `when`, `fromWhen`, `untilWhen`, `currentlyStoppingAt`, `lineName`, `operatorNames`, `additionalFilters`, `linesOfStops` (false) |

### Remarks, radar, reachable area, server info

| Method | Result | Options |
| --- | --- | --- |
| `RemarksAsync(...)` | `{ remarks, realtimeDataUpdatedAt }` | `from` (current time), `to` (null), `results` (100), `polylines` (false), `products` |
| `RadarAsync(double north, double west, double south, double east, ...)` | `{ movements, realtimeDataUpdatedAt }` | `when` (current time), `durationSeconds` (30), `frames` (3), `results` (256), `journeyId`, `products`, `polylines` (true), `subStops` (true), `entrances` (true), `linesOfStops` (false), `remarks` (false) |
| `RadarAsync(JsonObject boundingBox, ...)` | Same as coordinate overload | The bounding box must contain numeric `north`, `west`, `south`, and `east`; accepts the same options. |
| `ReachableFromAsync(string stationId, ...)` or `ReachableFromAsync(JsonObject address, ...)` | `{ reachable, realtimeDataUpdatedAt }` | `when` (current time), `maxDurationMinutes` (20; null means unlimited), `maxTransfers` (5), `products`, `polylines` (false), `subStops` (true), `entrances` (true), `linesOfStops` (false) |
| `ServerInfoAsync(...)` | `{ hciVersion, timetableStart, timetableEnd, serverTime, realtimeDataUpdatedAt }` | `versionInfo` (true) |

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

`SendAsync(string method, JsonObject request, bool includePolylineEncoding = false, ...)` sends a request body to the selected profile and returns the raw first service result as a `JsonNode?`. Set `includePolylineEncoding` to add `cfg.polyEnc = "GPA"` and parse polyline references.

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

HAFAS protocol failures throw `HafasException` or a typed subclass (`HafasAccessDeniedException`, `HafasInvalidRequestException`, `HafasNotFoundException`, `HafasServerException`). Inspect `HafasCode`, `HafasResponseId`, `HafasMessage`, `HafasDescription`, `IsCausedByServer`, and `ShouldRetry`.

`Retry.ExecuteAsync(operation, retries: 3, minimumDelay: TimeSpan.FromSeconds(5), factor: 3, cancellationToken)` retries non-HAFAS transient failures with exponential backoff; DNS name-resolution failures are not retried. `new Throttle(limit: 5, interval: TimeSpan.FromSeconds(1)).RunAsync(operation, cancellationToken)` limits operation starts to the configured rate (default: 5 per second).

Public helper modules are grouped under `HafasSharp.Format`, `HafasSharp.Parse`, and `HafasSharp.Lib`. They expose request formatters, date/time and JSON parsers, product filtering, polyline decoding, common-reference resolution, response parsing, profile validation, and journey slicing. Provider-specific helpers are under `HafasSharp.P.*`.
