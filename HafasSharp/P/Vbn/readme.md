# VBN profile for `HafasSharp`

The [*Verkehrsverbund Bremen/Niedersachsen (VBN)*](https://de.wikipedia.org/wiki/Verkehrsverbund_Bremen/Niedersachsen) is a public transportation provider for [Lower Saxony](https://en.wikipedia.org/wiki/Lower_Saxony). This profile adds *VBN*-specific customizations to `HafasSharp`.

## Usage

```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.Vbn;

using var client = new Hafas(Vbn.CreateProfile(), userAgent: "MyTransitApp/1.0 (contact@example.org)");
var locations = await client.LocationsAsync("oldenburg", results: 2);
```

See [Example.cs](Example.cs) for the corresponding `Example.RunAsync` helper.

## Customisations

- parses *VBN*-specific products (such as *Anrufverkehr*)
