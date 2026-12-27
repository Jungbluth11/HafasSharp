# PKP profile for `HafasSharp`

[*Polskie Koleje Państwowe (PKP)*](https://en.wikipedia.org/wiki/Polish_State_Railways) is the major national transport provider in Poland. This profile adds *PKP*-specific customizations to `HafasSharp`.

> [!CAUTION]
> Note that usage of the endpoint might be subject to [terms of service](http://regulamin.rozklad-pkp.pl). Please clarify first if you're allowed to access it.

> [!TIP]
> The endpoint applies IP-based Geoblocking with some false positives, so you might have additional steps to go through in order to access it.

## Usage

```csharp
using Hafas = global::HafasSharp.HafasClient;
using HafasSharp.P.Pkp;

using var client = new Hafas(Pkp.CreateProfile(), userAgent: "MyTransitApp/1.0 (contact@example.org)");
var locations = await client.LocationsAsync("kraków", results: 2);
```

See [Example.cs](Example.cs) for the corresponding `Example.RunAsync` helper.

## Customisations

- parses *PKP*-specific products (such as *TLK*)
