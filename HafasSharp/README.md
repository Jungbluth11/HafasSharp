# HafasSharp

**An asynchronous C# client for the mobile HAFAS APIs used by public transport providers.** HafasSharp is a .NET port of hafas-client-js, adapted to C# and common .NET conventions.

## Background

HaCon provides HAFAS, a public transport management system used by transport authorities and operators. Most operators run their own HAFAS deployment. Although deployments use similar terminology and API calls, their versions, configuration, and enabled features can differ. HafasSharp uses built-in provider profiles to account for many of those differences.

HafasSharp currently supports HAFAS mobile API (mgate) endpoints. It does not support HAFAS open API endpoints such as rest-proxy or OpenAPI services. A profile may expose only the methods supported by its provider.

Use a provider endpoint only when you are authorized to access it. Set a meaningful user agent so the endpoint operator can contact you about your application's traffic.

## Supported networks and endpoints

HafasSharp includes profiles for many public transport networks. See the [provider catalog](P/readme.md) for supported networks, profile IDs, provider-specific notes, and C# examples. Use ProviderProfiles.Names to list profile IDs and ProviderProfiles.Create(name) to create a profile.

## Installation

The repository provides a .NET project. To use it from another project in a source checkout, add a project reference:

    dotnet add reference ..\HafasSharp\HafasSharp.csproj

You can also reference the built HafasSharp.dll directly. The library build writes HafasSharp.xml next to it; keep both files together so IDEs can display the XML API documentation.

## Usage

Choose the built-in profile for the endpoint you want to query. Pass a user agent that identifies your application or provides contact information:

    using Hafas = global::HafasSharp.HafasClient;
    using HafasSharp.P;

    using var client = new Hafas(
        ProviderProfiles.Create("oebb"),
        userAgent: "MyTransitApp contact@example.org");

    var locations = await client.LocationsAsync("Berlin Hauptbahnhof");
    var journeys = await client.JourneysAsync("8089020", "8000261", results: 1);
    Console.WriteLine(journeys);

JourneysAsync returns a JsonNode containing a journeys array and realtimeDataUpdatedAt. Journey legs use public-transport fields such as trip IDs, lines, origins, destinations, departure and arrival times, platforms, and remarks. Other methods return parsed locations, station boards, trips, remarks, radar movements, and reachable stations.

## API

See [API.md](docs/API.md) for endpoint signatures, options, result shapes, DB configuration, and error handling.

Journey, board, nearby, remarks, radar, and reachable-area methods accept a products dictionary keyed by profile product IDs. Journey search also accepts walkingSpeed (slow, normal, or fast), accessibility, bike, viaStationId, startWithWalking, tickets, location objects, and an optional via location. Journeys from a trip accept a parsed stopover and destination object. Departures and arrivals can be filtered with lineId and directionId, and can include stopovers and remarks. DB profiles expose a firstClass load-factor option on both board methods.

Board, journey, journey-from-trip, refresh, trip, radar, reachable-area, line-trip, and trip-name parsing expose linesOfStops where their result contains stop or station locations. Radar also exposes a remarks parsing switch for its stopovers. Applicable methods expose subStops and entrances parsing switches. Journey search, refresh, trip details, and TripsByNameAsync can include the scheduledDays bitmap. TripsByNameAsync also accepts when, fromWhen, untilWhen, currentlyStoppingAt, lineName, operatorNames, and additionalFilters.

HafasProfile can be customized with an endpoint, client and authentication data, timezone, product definitions, and request checksum settings. Retry.ExecuteAsync and Throttle.RunAsync can wrap calls when an endpoint requires request pacing or retries.

Every endpoint accepts optional HafasRequestOptions. It can override the language and, for DB profile requests, the routing mode; it can also transform the mgate body or HTTP request. The equivalent TransformRequestBody and TransformRequest hooks on HafasProfile apply to every call made with that profile. Each hook receives a HafasRequestContext with the profile, method name, and per-call options.

### DB routing and fares

Pass HafasSharp.P.Db.JourneyOptions to JourneysAsync, JourneysFromTripAsync, or RefreshJourneyAsync for DB-specific routing and fare searches. It supports routing mode, bicycle transport, class, traveler age or age group, DB loyalty-card ID, and ticket details. DB journey responses parse fare prices and ticket offers when the endpoint includes them. GenerateUnreliableTicketUrls optionally adds best-effort DB offer-selection URLs derived from ticket metadata; those URLs may stop working when the DB website changes.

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

## Command-line tools

HafasSharp.DebugCli calls a provider endpoint and prints its JSON result. Pass the provider name, method name, positional arguments, and an optional JSON options object. HafasSharp.EndpointHciVersion queries ServerInfo and prints the endpoint's reported HCI version. HafasSharp.FixtureCompare parses local response fixtures without contacting a HAFAS endpoint.

    dotnet run --project Tools/DebugCli -- db serverInfo '{"versionInfo":true}'
    dotnet run --project Tools/EndpointHciVersion -- oebb --silent

FixtureCompare accepts a provider name and raw response fixture path to parse remarks; an optional warning ID filters its output. Its db-netz-test profile reproduces the generic product definitions used by the DB Netz JS parser fixture. The bvg-arrivals mode sends a local fixture through the C# arrivals parser and BVG hooks.

    dotnet build Tools/FixtureCompare/HafasSharp.FixtureCompare.csproj
    dotnet run --no-build --project Tools/FixtureCompare/HafasSharp.FixtureCompare.csproj -- vsn path/to/vsn-remarks.json
    dotnet run --no-build --project Tools/FixtureCompare/HafasSharp.FixtureCompare.csproj -- db-netz-test path/to/db-netz-remarks.json HIM_FREETEXT_447862
    dotnet run --no-build --project Tools/FixtureCompare/HafasSharp.FixtureCompare.csproj -- bvg-arrivals path/to/bvg-arrivals.json

## Tests

Run the C# tests from this directory:

    dotnet test ../HafasSharp.Tests/HafasSharp.Tests.csproj

The tests use local JSON fixtures and a stub HTTP handler. Provider profiles, product catalog fingerprints, and HAFAS error codes use hafas-client-js 6.3.6 (commit 885ea5ec) as the reference.

## Related projects

- [hafas-client](https://github.com/public-transport/hafas-client) — the JavaScript client this port follows.