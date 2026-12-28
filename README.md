# HafasSharp

**An asynchronous client for the "mobile APIs" of [HAFAS](https://de.wikipedia.org/wiki/HAFAS) public transport management systems**. HafasSharp is a .NET port of hafas-client, adapted to C# and common .NET conventions.

**[documentation](HafasSharp/docs/readme.md)**

## Background

[A company called HaCon](https://hacon.de) sells [a public transport management system called HAFAS](https://de.wikipedia.org/wiki/HAFAS) to public transport authorities and providers, mostly in Europe. It provides routing and departure information to their customers.

Most customers get their own, **separate HAFAS deployments**; They all use the same terminology and API calls, but have slightly different versions, configurations and sets of enabled features. Using [built-in endpoint-specific customisations](HafasSharp/P/readme.md), **`HafasSharp` abstracts most of these differences away, and supports additional features in some cases**. Check the [list of supported networks/endpoints](HafasSharp/P/readme.md) for more info.

*Note:* Currently, **`HafasSharp` only supports "mobile API" endpoints**, which are designed for and used by the respective official mobile app(s); These endpoints almost always have `mgate.exe` in the URL. This library *does not* support "open API" endpoints (often they have `rest-proxy` or `openapi` in the URL) yet, but [#134](https://github.com/public-transport/hafas-client/pull/134) contains work in progress.

Strictly speaking, permission is necessary to use this library with a HAFAS "mobile" endpoint. It merely tries to remove the *technical* barrier of accessing the data, in order to kick-start an ecosystem or apps and services that will eventually rely on [*openly available* data](https://opendatahandbook.org/solutions/en/Public-Transport-Data/).

## Supported networks and endpoints

HafasSharp includes profiles for many public transport networks. See the [provider catalog](HafasSharp/P/readme.md) for supported networks, profile IDs, provider-specific notes, and C# examples. Use ProviderProfiles.Names to list profile IDs and ProviderProfiles.Create(name) to create a profile.

## Installation

    dotnet add package HafasSharp

## Usage

This example uses the ÖBB profile to find a journey from Vienna to Salzburg. Replace the sample user agent with your application's name and contact details.

Search for each station by name with `LocationsAsync`. Setting `addresses` and `poi` to `false` limits the matches to stops and stations. The example uses the first match for each name and prints it so you can check which stations were selected. If a name is ambiguous, let the user choose from the matches.

```csharp
using System;
using System.Text.Json.Nodes;
using HafasSharp;
using HafasSharp.P;

using HafasClient client = new(
    ProviderProfiles.Create("oebb"),
    userAgent: "MyTransitApp/1.0 (contact@example.org)");

JsonNode? origins = await client.LocationsJsonAsync("Wien Hauptbahnhof", addresses: false, poi: false);
JsonNode? destinations = await client.LocationsJsonAsync("Salzburg Hauptbahnhof", addresses: false, poi: false);

if (origins is not JsonArray { Count: > 0 } from || from[0]?["id"]?.GetValue<string>() is not string originId ||
    destinations is not JsonArray { Count: > 0 } to || to[0]?["id"]?.GetValue<string>() is not string destinationId)
{
    Console.WriteLine("Could not resolve both station names to IDs.");

    return;
}

Console.WriteLine($"From {from[0]?["name"]} ({originId}) to {to[0]?["name"]} ({destinationId})");

JsonNode? journeys = await client.JourneysJsonAsync(originId, destinationId, results: 1);
Console.WriteLine(journeys);
```

JourneysJsonAsync returns a JsonNode containing a journeys array and realtimeDataUpdatedAt. Journey legs use public-transport fields such as trip IDs, lines, origins, destinations, departure and arrival times, platforms, and remarks. Other methods return parsed locations, station boards, trips, remarks, radar movements, and reachable stations.

## Documentation

The [documentation index](HafasSharp/docs/README.md) links to endpoint guides with C# examples, options, and result shapes. The [API overview](HafasSharp/docs/API.md) covers client setup, shared request options, and provider-specific behavior.

Journey, board, nearby, remarks, radar, and reachable-area methods accept a products dictionary keyed by profile product IDs. Journey search also accepts walkingSpeed (slow, normal, or fast), accessibility, bike, viaStationId, startWithWalking, tickets, location objects, and an optional via location. Journeys from a trip accept a parsed stopover and destination object. Departures and arrivals can be filtered with lineId and directionId, and can include stopovers and remarks. DB profiles expose a firstClass load-factor option on both board methods.

Board, journey, journey-from-trip, refresh, trip, radar, reachable-area, line-trip, and trip-name parsing expose linesOfStops where their result contains stop or station locations. Radar also exposes a remarks parsing switch for its stopovers. Applicable methods expose subStops and entrances parsing switches. Journey search, refresh, trip details, and TripsByNameAsync can include the scheduledDays bitmap. TripsByNameAsync also accepts when, fromWhen, untilWhen, currentlyStoppingAt, lineName, operatorNames, and additionalFilters.

HafasProfile can be customized with an endpoint, client and authentication data, timezone, product definitions, and request checksum settings. Retry.ExecuteAsync and Throttle.RunAsync can wrap calls when an endpoint requires request pacing or retries.

Every endpoint accepts optional HafasRequestOptions. It can override the language and, for DB profile requests, the routing mode; it can also transform the mgate body or HTTP request. The equivalent TransformRequestBody and TransformRequest hooks on HafasProfile apply to every call made with that profile. Each hook receives a HafasRequestContext with the profile, method name, and per-call options.

### DB routing and fares

Pass HafasSharp.P.Db.JourneyOptions to JourneysAsync, JourneysFromTripAsync, or RefreshJourneyAsync for DB-specific routing and fare searches. It supports routing mode, bicycle transport, class, traveler age or age group, DB loyalty-card ID, and ticket details. DB journey responses parse fare prices and ticket offers when the endpoint includes them. GenerateUnreliableTicketUrls optionally adds best-effort DB offer-selection URLs derived from ticket metadata; those URLs may stop working when the DB website changes.

```csharp
using HafasSharp.P.Db;

var dbJourneys = await client.JourneysAsync("8011160", "8000105", dbOptions: new JourneyOptions
{
    FirstClass = true,
    Age = 35,
    LoyaltyCardId = 3,
    Tickets = true,
    Bike = true,
    RoutingMode = RoutingModes.Hybrid
});
```

## Command-line tools

HafasSharp.DebugCli calls a provider endpoint and prints its JSON result. Pass the provider name, method name, positional arguments, and an optional JSON options object. HafasSharp.EndpointHciVersion queries ServerInfo and prints the endpoint's reported HCI version. HafasSharp.FixtureCompare parses local response fixtures without contacting a HAFAS endpoint.

    dotnet run --project HafasSharp/Tools/DebugCli -- db serverInfo '{"versionInfo":true}'
    dotnet run --project HafasSharp/Tools/EndpointHciVersion -- oebb --silent

FixtureCompare accepts a provider name and raw response fixture path to parse remarks; an optional warning ID filters its output. Its db-netz-test profile reproduces the generic product definitions used by the DB Netz JS parser fixture. The bvg-arrivals mode sends a local fixture through the C# arrivals parser and BVG hooks.

    dotnet build HafasSharp/Tools/FixtureCompare/HafasSharp.FixtureCompare.csproj
    dotnet run --no-build --project HafasSharp/Tools/FixtureCompare/HafasSharp.FixtureCompare.csproj -- vsn path/to/vsn-remarks.json
    dotnet run --no-build --project HafasSharp/Tools/FixtureCompare/HafasSharp.FixtureCompare.csproj -- db-netz-test path/to/db-netz-remarks.json HIM_FREETEXT_447862
    dotnet run --no-build --project HafasSharp/Tools/FixtureCompare/HafasSharp.FixtureCompare.csproj -- bvg-arrivals path/to/bvg-arrivals.json

## Tests

Run the C# tests from this directory:

    dotnet test HafasSharp.Tests/HafasSharp.Tests.csproj

The tests use local JSON fixtures and a stub HTTP handler. Provider profiles, product catalog fingerprints, and HAFAS error codes use hafas-client 6.3.6 as the reference.

## Related projects

- [hafas-client](https://github.com/public-transport/hafas-client) — the JavaScript client this port follows.

### Typed responses

Methods return the built-in struct by default. The optional final parameter `format` defaults to `ResultFormat.Struct`. Use the JSON method (for example, `StopJsonAsync` or `Station.FormatJson`) for raw JSON.

```csharp
using HafasSharp;


var stop = await client.StopAsync(stationId);
var board = await client.DeparturesAsync(stationId, format: ResultFormat.Struct);
var routes = await client.JourneysAsync(fromId, toId);
var matches = await client.LocationsAsync("Berlin");
```

LocationsAsync and NearbyAsync return `Stop[]?`. The other parsed endpoints use
ArrivalsResult, DeparturesResult, JourneysResult (including JourneysFromTripAsync), LinesResult,
RadarResult, ReachableResult, JourneyResult (RefreshJourneyAsync), RemarksResult, ServerInfo,
Stop, TripResult or TripsResult (TripsByNameAsync). SendAsync returns a ServiceResponse with the raw service response in Payload. Missing fields are nullable.

### Provider-specific properties

`Stop` implements `IStationDetails` for station identifiers, DB facilities, opening hours and grids.
`Journey` implements `IJourneyFares` for prices and tickets. BVG legs, trips and stopovers implement
`IOccupancy`. Properties are nullable when the provider omits them.

```csharp
var stop = await client.StopAsync(stationId);
var stationDhid = stop?.StationDhid;
var toiletsAvailable = stop?.Facilities?.Toilets?.Available;
var mondayHours = stop?.ReisezentrumOpeningHours?.Montag;

var routes = await client.JourneysAsync(fromId, toId);
var journey = routes?.Journeys?.FirstOrDefault();
var amount = journey?.Price?.Amount;
var occupancy = journey?.Legs?.FirstOrDefault().Occupancy;
```

DB facility values expose a boolean through `Available` or free text through `Description`.
Unmapped fields remain available on the owning model through `IProviderData.ProviderFields`.
