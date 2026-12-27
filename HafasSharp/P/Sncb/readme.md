# SNCB profile for `HafasSharp`

> [!IMPORTANT]
> The upstream project [reported that the SNCB HAFAS endpoint was shut down](https://github.com/public-transport/hafas-client/issues/284).
> The API responds with: "This feature is no longer available. To plan your trip, download the new SNCB app."

> [!TIP]
> **Alternative:** For Belgian railway data, consider using the [iRail API](https://api.irail.be/) instead.
> - Documentation: https://docs.irail.be/
> - GitHub: https://github.com/iRail

[*Société nationale des chemins de fer belges (SNCB)*/*Nationale Maatschappij der Belgische Spoorwegen (NMBS)*](https://en.wikipedia.org/wiki/National_Railway_Company_of_Belgium) is the major public transport provider of [Belgium](https://en.wikipedia.org/wiki/Belgium). This profile adds *SNCB*-specific customizations to `HafasSharp`.

## Usage

```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.Sncb;

using var client = new Hafas(Sncb.CreateProfile(), userAgent: "MyTransitApp/1.0 (contact@example.org)");
var locations = await client.LocationsAsync("gent");
```

See [Example.cs](Example.cs) for the corresponding `Example.RunAsync` helper.

## Customisations

- parses *SNCB*-specific products
