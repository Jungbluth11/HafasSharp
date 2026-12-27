# Salzburg profile for `HafasSharp`

The government of [Salzburg](https://en.wikipedia.org/wiki/Salzburg) operates a [public transport planner](https://verkehrsauskunft.salzburg.gv.at). This profile adds support for it to `HafasSharp`.

## Usage

```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.Salzburg;

using var client = new Hafas(Salzburg.CreateProfile(), userAgent: "MyTransitApp/1.0 (contact@example.org)");
var locations = await client.LocationsAsync("krankenhaus", results: 3);
```

See [Example.cs](Example.cs) for the corresponding `Example.RunAsync` helper.
