# S-Bahn München profile for `HafasSharp`

[*S-Bahn München*](https://en.wikipedia.org/wiki/Munich_S-Bahn) runs commuter trains in [Munich](https://en.wikipedia.org/wiki/Munich). This profile adapts `HafasSharp` to their HAFAS endpoint.

## Usage

```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.SbahnMuenchen;

using var client = new Hafas(SbahnMuenchen.CreateProfile(), userAgent: "MyTransitApp/1.0 (contact@example.org)");
var locations = await client.LocationsAsync("mittersendling", results: 5);
```

See [Example.cs](Example.cs) for the corresponding `Example.RunAsync` helper.
