# INSA profile for `HafasSharp`

The [Nahverkehr Sachsen-Anhalt (NASA)](https://de.wikipedia.org/wiki/Nahverkehrsservice_Sachsen-Anhalt) offers [Informationssystem Nahverkehr Sachsen-Anhalt (INSA)](https://insa.de) to distribute their public transport data.

## Usage

```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.Insa;

using var client = new Hafas(Insa.CreateProfile(), userAgent: "MyTransitApp contact@example.org");
var locations = await client.LocationsAsync("Magdeburg Hbf", results: 2);
```

See [Example.cs](Example.cs) for the corresponding `Example.RunAsync` helper.

## Customisations

- parses *INSA*-specific products (such as *Tourism Train*)
