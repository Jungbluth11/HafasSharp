# DB profile for `HafasSharp`

[*Deutsche Bahn (DB)*](https://en.wikipedia.org/wiki/Deutsche_Bahn) is the largest German long-distance public transport company. This profile adds *DB*-specific customizations to `HafasSharp`.

> [!IMPORTANT]
> The upstream project [reported that the DB HAFAS endpoint was shut down](https://github.com/public-transport/hafas-client/issues/331).

## Usage

```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.Db;

using var client = new Hafas(Db.CreateProfile(), userAgent: "MyTransitApp/1.0 (contact@example.org)");
var locations = await client.LocationsAsync("Berlin Jungfernheide");
```

See [Example.cs](Example.cs) for the corresponding `Example.RunAsync` helper.

## Customisations

- Supports first- and second-class travel, loyalty cards and routing modes through [JourneyOptions](JourneyOptions.cs).
- Parses DB-specific products such as InterCity-Express, along with ticket prices and offers when supplied by the endpoint.
- Adds station facilities and service center opening hours to parsed locations when the endpoint includes them.

### Additional station info

[LocationParsing](LocationParsing.cs) adds fields such as the ones below to the JSON returned by `StopAsync`. The values shown are illustrative.

```json
{
  "type": "station",
  "id": "8004585",
  "name": "Oberstdorf",
  "facilities": {
    "parkingLots": true,
    "stepFreeAccess": true
  },
  "reisezentrumOpeningHours": {
    "Mo": "08:00-18:00"
  }
}
```

## Journey options

Pass the DB-specific options to `JourneysAsync` through `dbOptions`. This example requests second-class travel with a BahnCard 25 and uses hybrid routing. `RoutingModes.Realtime` is the default.

```csharp
var journeys = await client.JourneysAsync("8011160", "8000105", dbOptions: new JourneyOptions
{
    FirstClass = false,
    LoyaltyCardId = LoyaltyCards.Format(LoyaltyCards.Bahncard, discount: 25, travelClass: 2),
    RoutingMode = RoutingModes.Hybrid,
    Tickets = true
});
```

See the [DB options in the API reference](../../docs/API.md#db-options) for the available settings.
