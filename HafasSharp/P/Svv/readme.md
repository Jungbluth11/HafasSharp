# SVV profile for `HafasSharp`

[*Salzburger Verkehrsverbund (SVV)*](https://de.wikipedia.org/wiki/Salzburger_Verkehrsverbund) is the local transit authority of [Salzburg](https://en.wikipedia.org/wiki/Salzburg). This profile adds *SVV*-specific customizations to `HafasSharp`.

## Usage

```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.Svv;

using var client = new Hafas(Svv.CreateProfile(), userAgent: "MyTransitApp/1.0 (contact@example.org)");
var locations = await client.LocationsAsync("salzburg sam", results: 2);
```

See [Example.cs](Example.cs) for the corresponding `Example.RunAsync` helper.

## Customisations

- parses *SVV*-specific products
