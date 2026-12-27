# VSN profile for `HafasSharp`
[*Verkehrsverbund Süd-Niedersachsen (VSN)*](https://de.wikipedia.org/wiki/Verkehrsverbund_S%C3%BCd-Niedersachsen) is the local transport provider south [Lower Saxony](https://en.wikipedia.org/wiki/Lower_Saxony). This profile adds *VSN*-specific customizations to `HafasSharp`.

## Usage
```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.Vsn;

using var client = new Hafas(Vsn.CreateProfile(), userAgent: "MyTransitApp/1.0 (contact@example.org)");
var locations = await client.LocationsAsync("jugendherberge", results: 2);
```

See [Example.cs](Example.cs) for the corresponding `Example.RunAsync` helper.

## Customisations
- parses *VSN*-specific products
