# IVB profile for `HafasSharp`

[*Innsbrucker Verkehrsbetriebe (IVB)*](https://de.wikipedia.org/wiki/Innsbrucker_Verkehrsbetriebe_und_Stubaitalbahn) is the local transport provider of [Innsbruck](https://en.wikipedia.org/wiki/Innsbruck). This profile adds *IVB* support to `HafasSharp`.

## Usage

```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.Ivb;

using var client = new Hafas(Ivb.CreateProfile(), userAgent: "MyTransitApp/1.0 (contact@example.org)");
var locations = await client.LocationsAsync("griesauweg", results: 3);
```

See [Example.cs](Example.cs) for the corresponding `Example.RunAsync` helper.
