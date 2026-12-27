# CMTA profile for `HafasSharp`

[*Capital Metropolitan Transportation Authority (CMTA)* or *CapMetro*](https://en.wikipedia.org/wiki/Capital_Metropolitan_Transportation_Authority) is a public transportation provider serving [Austin, Texas](https://en.wikipedia.org/wiki/Austin,_Texas) metropolitan area. This profile adds *CMTA*-specific customizations to `HafasSharp`.

## Usage

```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.Cmta;

using var client = new Hafas(Cmta.CreateProfile(), userAgent: "MyTransitApp/1.0 (contact@example.org)");
var locations = await client.LocationsAsync("Westgate", results: 2);
```

See [Example.cs](Example.cs) for the corresponding `Example.RunAsync` helper.

## Customisations

- parses *CMTA*-specific products (such as *MetroRapid* and *MetroRail*)
