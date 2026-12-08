# HafasSharp profiles

A profile configures the endpoint, supported methods, products and parsing behavior for a HAFAS deployment. Each built-in profile has a `CreateProfile()` method and a C# location-search example. Use `ProviderProfiles.Names` to list the profiles and `ProviderProfiles.Create(name)` to select one by its ID.

| Network | Profile ID | Documentation | C# example |
| --- | --- | --- | --- |
| [Deutsche Bahn (DB)](https://en.wikipedia.org/wiki/Deutsche_Bahn) | `db` | [Db](Db/readme.md) | [Example.cs](Db/Example.cs) |
| [Polskie Koleje Państwowe (PKP)](https://en.wikipedia.org/wiki/Polish_State_Railways) | `pkp` | [Pkp](Pkp/readme.md) | [Example.cs](Pkp/Example.cs) |
| [Belgian National Railways (SNCB/NMBS)](https://en.wikipedia.org/wiki/National_Railway_Company_of_Belgium) | `sncb` | [Sncb](Sncb/readme.md) | [Example.cs](Sncb/Example.cs) |
| [*Iarnród Éireann* (Irish Rail)](https://en.wikipedia.org/wiki/Iarnród_Éireann) | `irish-rail` | [IrishRail](IrishRail/readme.md) | [Example.cs](IrishRail/Example.cs) |
| [Berlin & Brandenburg public transport (VBB)](https://en.wikipedia.org/wiki/Verkehrsverbund_Berlin-Brandenburg) | `vbb` | [Vbb](Vbb/readme.md) | [Example.cs](Vbb/Example.cs) |
| [Berlin public transport (BVG)](https://en.wikipedia.org/wiki/Berliner_Verkehrsbetriebe) | `bvg` | [Bvg](Bvg/readme.md) | [Example.cs](Bvg/Example.cs) |
| [Österreichische Bundesbahnen (ÖBB)](https://en.wikipedia.org/wiki/Austrian_Federal_Railways) | `oebb` | [Oebb](Oebb/readme.md) | [Example.cs](Oebb/Example.cs) |
| [*Mobilitéitszentral* (Luxembourg)](https://www.mobiliteit.lu/) | `mobiliteit-lu` | [MobiliteitLu](MobiliteitLu/readme.md) | [Example.cs](MobiliteitLu/Example.cs) |
| [Bay Area Rapid Transit (BART)](https://en.wikipedia.org/wiki/Bay_Area_Rapid_Transit) | `bart` | [Bart](Bart/readme.md) | [Example.cs](Bart/Example.cs) |
| [Des Moines Area Rapid Transit (DART)](https://en.wikipedia.org/wiki/Des_Moines_metropolitan_area) | `dart` | [Dart](Dart/readme.md) | [Example.cs](Dart/Example.cs) |
| [Nahverkehr Sachsen-Anhalt (NASA)](https://de.wikipedia.org/wiki/Nahverkehrsservice_Sachsen-Anhalt)/[INSA](https://insa.de) | `insa` | [Insa](Insa/readme.md) | [Example.cs](Insa/Example.cs) |
| [Nahverkehrsverbund Schleswig-Holstein (NAH.SH)](https://de.wikipedia.org/wiki/Nahverkehrsverbund_Schleswig-Holstein) | `nahsh` | [Nahsh](Nahsh/readme.md) | [Example.cs](Nahsh/Example.cs) |
| [Rhein-Main-Verkehrsverbund (RMV)](https://en.wikipedia.org/wiki/Rhein-Main-Verkehrsverbund) | `rmv` | [Rmv](Rmv/readme.md) | [Example.cs](Rmv/Example.cs) |
| [Austin, Texas (CMTA/*CapMetro*)](https://en.wikipedia.org/wiki/Capital_Metropolitan_Transportation_Authority) | `cmta` | [Cmta](Cmta/readme.md) | [Example.cs](Cmta/Example.cs) |
| [*S-Bahn München*](https://en.wikipedia.org/wiki/Munich_S-Bahn) | `sbahn-muenchen` | [SbahnMuenchen](SbahnMuenchen/readme.md) | [Example.cs](SbahnMuenchen/Example.cs) |
| *Saarfahrplan*/VGS ([Saarland](https://en.wikipedia.org/wiki/Saarland)) | `saarfahrplan` | [Saarfahrplan](Saarfahrplan/readme.md) | [Example.cs](Saarfahrplan/Example.cs) |
| [Société Nationale des Chemins de Fer Luxembourgeois (CFL)](https://en.wikipedia.org/wiki/Société_Nationale_des_Chemins_de_Fer_Luxembourgeois) | `cfl` | [Cfl](Cfl/readme.md) | [Example.cs](Cfl/Example.cs) |
| [*Nordhessischer Verkehrsverbund (NVV)*](https://en.wikipedia.org/wiki/Nordhessischer_Verkehrsverbund) ([Hesse](https://en.wikipedia.org/wiki/Hesse)) | `nvv` | [Nvv](Nvv/readme.md) | [Example.cs](Nvv/Example.cs) |
| [*mobil.nrw*](https://www.mobil.nrw) | `mobil-nrw` | [MobilNrw](MobilNrw/readme.md) | [Example.cs](MobilNrw/Example.cs) |
| *DB Busradar NRW* ([DB Regio Bus](https://en.wikipedia.org/wiki/DB_Regio#Bus_division_(DB_Regio_Bus))) | `db-busradar-nrw` | [DbBusradarNrw](DbBusradarNrw/readme.md) | [Example.cs](DbBusradarNrw/Example.cs) |
| [Verkehrsverbund Süd-Niedersachsen (VSN)](https://de.wikipedia.org/wiki/Verkehrsverbund_S%C3%BCd-Niedersachsen) | `vsn` | [Vsn](Vsn/readme.md) | [Example.cs](Vsn/Example.cs) |
| [Ingolstädter Verkehrsgesellschaft (INVG)](https://de.wikipedia.org/wiki/Ingolstädter_Verkehrsgesellschaft) | `invg` | [Invg](Invg/readme.md) | [Example.cs](Invg/Example.cs) |
| [Verkehrsverbund Bremen/Niedersachsen (VBN)](https://de.wikipedia.org/wiki/Verkehrsverbund_Bremen/Niedersachsen) | `vbn` | [Vbn](Vbn/readme.md) | [Example.cs](Vbn/Example.cs) |
| [Verkehrsverbund Rhein-Neckar (VRN)](https://en.wikipedia.org/wiki/Verkehrsverbund_Rhein-Neckar) | `vrn` | [Vrn](Vrn/readme.md) | [Example.cs](Vrn/Example.cs) |
| [Rostocker Straßenbahn AG (RSAG)](https://de.wikipedia.org/wiki/Rostocker_Straßenbahn_AG) | `rsag` | [Rsag](Rsag/readme.md) | [Example.cs](Rsag/Example.cs) |
| [Verkehrsverbund Mittelthüringen (VMT)](https://en.wikipedia.org/wiki/Verkehrsverbund_Mittelthüringen) | `vmt` | [Vmt](Vmt/readme.md) | [Example.cs](Vmt/Example.cs) |
| [Verkehrsgemeinschaft Osnabrück (VOS)](https://de.wikipedia.org/wiki/Verkehrsgemeinschaft_Osnabrück) | `vos` | [Vos](Vos/readme.md) | [Example.cs](Vos/Example.cs) |
| [Aachener Verkehrsverbund (AVV)](https://de.wikipedia.org/wiki/Aachener_Verkehrsverbund) | `avv` | [Avv](Avv/readme.md) | [Example.cs](Avv/Example.cs) |
| [Kölner Verkehrs-Betriebe (KVB)](https://de.wikipedia.org/wiki/Kölner_Verkehrs-Betriebe) | `kvb` | [Kvb](Kvb/readme.md) | [Example.cs](Kvb/Example.cs) |
| [Rejseplanen in Denmark](http://www.rejseplanen.dk) | `rejseplanen` | [Rejseplanen](Rejseplanen/readme.md) | [Example.cs](Rejseplanen/Example.cs) |
| [Innsbrucker Verkehrsbetriebe (IVB)](https://de.wikipedia.org/wiki/Innsbrucker_Verkehrsbetriebe_und_Stubaitalbahn) | `ivb` | [Ivb](Ivb/readme.md) | [Example.cs](Ivb/Example.cs) |
| [Oberösterreichischer Verkehrsverbund (OÖVV)](https://de.wikipedia.org/wiki/Oberösterreichischer_Verkehrsverbund) | `ooevv` | [Ooevv](Ooevv/readme.md) | [Example.cs](Ooevv/Example.cs) |
| [Salzburg](https://en.wikipedia.org/wiki/Salzburg) | `salzburg` | [Salzburg](Salzburg/readme.md) | [Example.cs](Salzburg/Example.cs) |
| [Steirischer Verkehrsverbund (STV)](https://de.wikipedia.org/wiki/Steirischer_Verkehrsverbund) | `stv` | [Stv](Stv/readme.md) | [Example.cs](Stv/Example.cs) |
| [Salzburger Verkehrsverbund (SVV)](https://de.wikipedia.org/wiki/Salzburger_Verkehrsverbund) | `svv` | [Svv](Svv/readme.md) | [Example.cs](Svv/Example.cs) |
| [Verkehrsverbund Tirol (VVT)](https://de.wikipedia.org/wiki/Verkehrsverbund_Tirol) | `vvt` | [Vvt](Vvt/readme.md) | [Example.cs](Vvt/Example.cs) |
| [Verkehrsverbund Ost-Region (VOR)](https://de.wikipedia.org/wiki/Verkehrsverbund_Ost-Region) | `vor` | [Vor](Vor/readme.md) | [Example.cs](Vor/Example.cs) |
| [*Kärntner Linien/Verkehrsverbund Kärnten (VKG/VVK)*](https://de.wikipedia.org/wiki/Verkehrsverbund_Kärnten) | `vkg` | [Vkg](Vkg/readme.md) | [Example.cs](Vkg/Example.cs) |
| [Verkehrsverbund Vorarlberg (VVV)](https://de.wikipedia.org/wiki/Verkehrsverbund_Vorarlberg) | `vvv` | [Vvv](Vvv/readme.md) | [Example.cs](Vvv/Example.cs) |
| [*Transports publics genevois (TPG)*](https://en.wikipedia.org/wiki/Geneva_Public_Transport) (Geneva) | `tpg` | [Tpg](Tpg/readme.md) | [Example.cs](Tpg/Example.cs) |
| [*BLS AG*](https://en.wikipedia.org/wiki/BLS_AG) (Bern) | `bls` | [Bls](Bls/readme.md) | [Example.cs](Bls/Example.cs) |
| [Zürich public transport (ZVV)](https://en.wikipedia.org/wiki/Zürcher_Verkehrsverbund) | `zvv` | [Zvv](Zvv/readme.md) | [Example.cs](Zvv/Example.cs) |

## Custom profiles

Create a [HafasProfile](../HafasProfile.cs) with the endpoint, protocol version, client metadata, authentication and products required by your provider. Pass it to the `HafasClient` constructor with your application's user agent.

```csharp
using System.Text.Json.Nodes;
using HafasSharp;
using Hafas = global::HafasSharp.HafasClient;

static Hafas CreateClient(Uri endpoint, string version, JsonObject clientMetadata,
    JsonObject authentication, IReadOnlyList<HafasProduct> products, string userAgent)
{
    var profile = new HafasProfile
    {
        Endpoint = endpoint,
        ProtocolVersion = version,
        Client = clientMetadata,
        Authentication = authentication,
        Products = products
    };

    return new Hafas(profile, userAgent);
}
```

See [provider configuration in the API reference](../docs/API.md#shared-options-and-provider-configuration) for the available settings and request hooks.
