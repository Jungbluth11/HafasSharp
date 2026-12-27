# VOS profile for `HafasSharp`

[*Verkehrsgemeinschaft Osnabrück (VOS)*](https://de.wikipedia.org/wiki/Verkehrsgemeinschaft_Osnabrück) is the local transport provider of [Osnabrück](https://en.wikipedia.org/wiki/Osnabrück). This profile adds *VOS* support to `HafasSharp`.

## Usage

```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.Vos;

using var client = new Hafas(Vos.CreateProfile(), userAgent: "MyTransitApp/1.0 (contact@example.org)");
var locations = await client.LocationsAsync("finkenweg", results: 3);
```

See [Example.cs](Example.cs) for the corresponding `Example.RunAsync` helper.
