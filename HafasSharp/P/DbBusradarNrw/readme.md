# DB Busradar NRW profile for `HafasSharp`

[*DB Busradar NRW*](https://www.bahn.de/westfalenbus/view/fahrplan/busradar.shtml) is a mobile application used in [North Rhine-Westphalia](https://en.wikipedia.org/wiki/North_Rhine-Westphalia).
It shows realtime locations and arrival/departure information for vehicles operated by bus companies which are part of [DB Regio Bus](https://www.dbregio.de/db_regio/view/wir/bus.shtml) in NRW, namely:
- [BVR Busverkehr Rheinland GmbH](https://www.rheinlandbus.de/) (DB Rheinlandbus)
- [WB Westfalen Bus GmbH](https://www.westfalenbus.de/) (DB Westfalenbus)
- [BVO Busverkehr Ostwestfalen GmbH](https://www.ostwestfalen-lippe-bus.de) (DB Ostwestfalen-Lippe-Bus)

This profile adapts `HafasSharp` to the HAFAS endpoint used by the application.

## Usage

```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.DbBusradarNrw;

using var client = new Hafas(DbBusradarNrw.CreateProfile(), userAgent: "MyTransitApp/1.0 (contact@example.org)");
var locations = await client.LocationsAsync("Hagen Vorhalle");
```

See [Example.cs](Example.cs) for the corresponding `Example.RunAsync` helper.
