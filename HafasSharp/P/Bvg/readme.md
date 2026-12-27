# BVG profile for `HafasSharp`

[*Berliner Verkehrsbetriebe (BVG)*](https://en.wikipedia.org/wiki/Berliner_Verkehrsbetriebe) is the major local transport provider in [Berlin](https://en.wikipedia.org/wiki/Berlin). This profile adds *BVG*-specific customizations to `HafasSharp`.

## Usage

```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.Bvg;

using var client = new Hafas(Bvg.CreateProfile(), userAgent: "MyTransitApp/1.0 (contact@example.org)");
var locations = await client.LocationsAsync("Alexanderplatz", results: 2);
```

See [Example.cs](Example.cs) for the corresponding `Example.RunAsync` helper.

## Customisations

- parses *BVG*-specific products (such as *X-Bus*)
- strips parts from station names that are unnecessary in the Berlin context
- parses line names to give more information (e.g. "Is it an express bus?")
- renames *Ringbahn* line names to contain `⟳` and `⟲`
