# VOR profile for `HafasSharp`

[*Verkehrsverbund Ost-Region (VOR)*](https://de.wikipedia.org/wiki/Verkehrsverbund_Ost-Region) is the local transport provider of [Vienna](https://en.wikipedia.org/wiki/Vienna), [Lower Austria](https://en.wikipedia.org/wiki/Lower_Austria) and [Burgenland](https://en.wikipedia.org/wiki/Burgenland); It runs its apps under the [*AnachB*](https://anachb.vor.at) brand. This profile adds *VOR*/*AnachB* support to `HafasSharp`.

## Usage

```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.Vor;

using var client = new Hafas(Vor.CreateProfile(), userAgent: "MyTransitApp/1.0 (contact@example.org)");
var locations = await client.LocationsAsync("schlossplatz", results: 3);
```

See [Example.cs](Example.cs) for the corresponding `Example.RunAsync` helper.
