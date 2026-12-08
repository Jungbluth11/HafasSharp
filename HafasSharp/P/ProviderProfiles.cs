using System.Text.Json;
using System.Text.Json.Nodes;

namespace HafasSharp.P;

/// <summary>Catalog of built-in profiles for supported HAFAS providers.</summary>
public static class ProviderProfiles
{
    private static readonly Lazy<Dictionary<string, List<HafasProduct>>> ProductCatalog = new(LoadProductCatalog);

    private static readonly HashSet<string> RadarProviders = new(StringComparer.OrdinalIgnoreCase)
    {
        "avv",
        "bart",
        "bls",
        "bvg",
        "cfl",
        "cmta",
        "dart",
        "db",
        "db-busradar-nrw",
        "insa",
        "invg",
        "irish-rail",
        "mobil-nrw",
        "mobiliteit-lu",
        "nahsh",
        "nvv",
        "oebb",
        "pkp",
        "rejseplanen",
        "rmv",
        "rsag",
        "saarfahrplan",
        "sbahn-muenchen",
        "sncb",
        "tpg",
        "vbb",
        "vbn",
        "vmt",
        "vos",
        "vrn",
        "vsn",
        "zvv"
    };

    private static readonly HashSet<string> ReachableProviders = new(StringComparer.OrdinalIgnoreCase)
    {
        "avv",
        "bart",
        "bls",
        "bvg",
        "cfl",
        "cmta",
        "dart",
        "db",
        "insa",
        "ivb",
        "kvb",
        "mobil-nrw",
        "mobiliteit-lu",
        "nahsh",
        "nvv",
        "oebb",
        "ooevv",
        "pkp",
        "rmv",
        "rsag",
        "saarfahrplan",
        "salzburg",
        "sbahn-muenchen",
        "sncb",
        "stv",
        "svv",
        "tpg",
        "vbb",
        "vbn",
        "vkg",
        "vmt",
        "vor",
        "vos",
        "vrn",
        "vsn",
        "vvt",
        "vvv",
        "zvv"
    };

    private static readonly HashSet<string> TripProviders = new(StringComparer.OrdinalIgnoreCase)
    {
        "avv",
        "bart",
        "bls",
        "bvg",
        "cfl",
        "cmta",
        "dart",
        "db",
        "db-busradar-nrw",
        "insa",
        "invg",
        "irish-rail",
        "ivb",
        "kvb",
        "mobil-nrw",
        "mobiliteit-lu",
        "nahsh",
        "nvv",
        "oebb",
        "ooevv",
        "pkp",
        "rejseplanen",
        "rmv",
        "rsag",
        "saarfahrplan",
        "salzburg",
        "sbahn-muenchen",
        "sncb",
        "stv",
        "svv",
        "tpg",
        "vbb",
        "vbn",
        "vkg",
        "vmt",
        "vor",
        "vos",
        "vrn",
        "vsn",
        "vvt",
        "vvv",
        "zvv"
    };

    private static readonly IReadOnlyDictionary<string, ClientSettings> Clients =
        new Dictionary<string, ClientSettings>(StringComparer.OrdinalIgnoreCase)
        {
            ["avv"] = new("WEB", "AVV_AACHEN", "webapp"),
            ["bart"] = new("WEB", "BART", "webapp"),
            ["bls"] = new("WEB", "HAFAS", "webapp"),
            ["bvg"] = new("WEB", "VBB", "webapp", 10002),
            ["cfl"] = new("IPH", "HAFAS", "cflPROD-STORE", "4000000"),
            ["cmta"] = new("IPH", "CMTA", "CapMetro", "2"),
            ["dart"] = new("WEB", "DART", "webapp"),
            ["db"] = new("AND", "DB", "DB Navigator", 21120000),
            ["db-busradar-nrw"] = new("AND", "DB-REGIO", "DB Busradar NRW", 3000000),
            ["insa"] = new("IPH", "NASA", "nasaPROD", "4000200"),
            ["invg"] = new("IPH", "INVG", "invgPROD-APPSTORE-LIVE", "1040000"),
            ["irish-rail"] = new("IPA", "IRISHRAIL", "IrishRailPROD-APPSTORE", "4000100"),
            ["ivb"] = new("WEB", "VAO", "webapp"),
            ["kvb"] = new("WEB", "HAFAS", "webapp", Context: "vs_webapp"),
            ["mobil-nrw"] = new("IPH", "DB-REGIO-NRW", "NRW", "6000300"),
            ["mobiliteit-lu"] = new("WEB", "MMILUX", "webapp"),
            ["nahsh"] = new("IPH", "NAHSH", "NAHSHPROD", "3000700"),
            ["nvv"] = new("IPH", "NVV", "NVVMobilPROD_APPSTORE", "5000300"),
            ["oebb"] = new("IPH", "OEBB", "oebbPROD-ADHOC", "6030600"),
            ["ooevv"] = new("AND", "VAO", null),
            ["pkp"] = new("AND", "HAFAS", null),
            ["rejseplanen"] = new("AND", "DK", null),
            ["rmv"] = new("WEB", "RMV", "webapp"),
            ["rsag"] = new("WEB", "RSAG", "webapp"),
            ["saarfahrplan"] = new("AND", "ZPS-SAAR", "Saarfahrplan", 1000070),
            ["salzburg"] = new("WEB", "VAO", "webapp"),
            ["sbahn-muenchen"] = new("IPH", "DB-REGIO-MVV", "MuenchenNavigator", "5010100"),
            ["sncb"] = new("IPH", "SNCB", "sncb", "4030200"),
            ["stv"] = new("WEB", "VAO", "webapp"),
            ["svv"] = new("WEB", "VAO", "webapp"),
            ["tpg"] = new("WEB", "HAFAS", "webapp"),
            ["vbb"] = new("WEB", "VBB", "VBB WebApp", Context: "vs_webapp_vbb"),
            ["vbn"] = new("IPH", "VBN", "vbn", "6000000"),
            ["vkg"] = new("WEB", "VAO", "webapp"),
            ["vmt"] = new("WEB", "VMT", "webapp", "10010"),
            ["vor"] = new("AND", "VAO", null),
            ["vos"] = new("WEB", "SWO", "webapp"),
            ["vrn"] = new("IPH", "DB-REGIO-VRN", "VRN", "6000400"),
            ["vsn"] = new("IPA", "VSN", "vsn", "5030100"),
            ["vvt"] = new("WEB", "VAO", "webapp"),
            ["vvv"] = new("AND", "VAO", null),
            ["zvv"] = new("IPH", "ZVV", "zvvPROD-STORE", "6000400")
        };

    private static readonly IReadOnlyDictionary<string, Provider> Providers =
        new Dictionary<string, Provider>(StringComparer.OrdinalIgnoreCase)
        {
            ["avv"] = new("https://auskunft.avv.de/bin/mgate.exe", "4vV1AcH3N511icH", Version: "1.26", Language: "de"),
            ["bart"] = new("https://planner.bart.gov/bin/mgate.exe", "kEwHkFUCIL500dym", Version: "1.40"),
            ["bls"] = new("https://bls.hafas.de/bin/mgate.exe", "3jkAncud78HSoqclmN54812A", Version: "1.46", Language: "de"),
            ["bvg"] = new("https://bvg-apps-ext.hafas.de/bin/mgate.exe", "dVg4TZbW8anjx9ztPwe2uk4LVRi9wO",
                "BVG.1", "1.72", "de"),
            ["cfl"] = new("https://horaires.cfl.lu/bin/mgate.exe", "ALT2vl7LAFDFu2dz", Version: "1.43", Language: "de"),
            ["cmta"] = new("https://capmetro.hafas.cloud/bin/mgate.exe", "ioslaskdcndrjcmlsd", Version: "1.40"),
            ["dart"] = new("https://dart.hafas.de/bin/mgate.exe", "XNFGL2aSkxfDeK8N4waOZnsdJ", Version: "1.35"),
            ["db"] = new("https://reiseauskunft.bahn.de/bin/mgate.exe", "n91dB8Z77MLdoR0K", "DB.R22.04.a",
                "1.78", Salt: "6264493855566A34304B356676787766", AddChecksum: true, SaltIsHex: true),
            ["db-busradar-nrw"] = new("https://db-regio.hafas.de/bin/mgate.exe", "OGBAqytjHhCvr0J4", "DB.REGIO.1",
                "1.45", "de"),
            ["insa"] = new("https://reiseauskunft.insa.de/bin/mgate.exe", "nasa-apps", Version: "1.44", Language: "de"),
            ["invg"] = new("https://fpa.invg.de/bin/mgate.exe", "GITvwi3BGOmTQ2a5", Version: "1.39", Language: "de"),
            ["irish-rail"] = new("https://journeyplanner.irishrail.ie/bin/mgate.exe", "P9bplgVCGnozdgQE",
                Version: "1.33", Language: "ga", Salt: "i5s7m3q9z6b4k1c2", AddMicMac: true),
            ["ivb"] = new("https://fahrplan.ivb.at/bin/mgate.exe", "wf7mcf9bv3nv8g5f", Version: "1.32", Language: "de"),
            ["kvb"] = new("https://auskunft.kvb.koeln/gate", "Rt6foY5zcTTRXMQs", Version: "1.42", Language: "de"),
            ["mobil-nrw"] = new("https://nrw.hafas.de/bin/mgate.exe", "Kdf0LNRWYg5k3499", Version: "1.34", Language: "de"),
            ["mobiliteit-lu"] = new("https://cdt.hafas.de/bin/mgate.exe", "SkC81GuwuzL4e0", Version: "1.43", Language: "de"),
            ["nahsh"] = new("https://nah.sh.hafas.de/bin/mgate.exe", "r0Ot9FLFNAFxijLW", Version: "1.30", Language: "de"),
            ["nvv"] = new("https://auskunft.nvv.de/auskunft/bin/app/mgate.exe", "Kt8eNOH7qjVeSxNA", "NVV.6.0",
                "1.45", "de"),
            ["oebb"] = new("https://fahrplan.oebb.at/bin/mgate.exe", "OWDL4fE4ixNiPBBm", Version: "1.45", Language: "de"),
            ["ooevv"] = new("https://app.verkehrsauskunft.at/bin/mgate.exe", "and20201hf7mcf9bv3nv8g5f",
                "VAO.11", "1.27", "de", "6633673735743766726667323938336A", AddMicMac: true, SaltIsHex: true, AuthType: "USER",
                User: "mobile", Password: "87a6f8ZbnBih32"),
            ["pkp"] = new("https://mobil.rozklad-pkp.pl:8019/bin/mgate.exe", "DrxJYtYZQpEBCtcb", Version: "1.21", Language: "pl"),
            ["rejseplanen"] = new("https://mobilapps.rejseplanen.dk/bin/iphone.exe", "irkmpm9mdznstenr-android",
                "DK.9", "1.43", "dk"),
            ["rmv"] = new("https://www.rmv.de/auskunft/bin/jp/mgate.exe", "x0k4ZR33ICN9CWmj", "RMV.1",
                "1.44", "de"),
            ["rsag"] = new("https://fahrplan.rsag-online.de/bin/mgate.exe", "tF5JTs25rzUhGrrl", "VBN.2",
                "1.42", "de"),
            ["saarfahrplan"] = new("https://saarfahrplan.de/bin/mgate.exe", "51XfsVqgbdA6oXzHrx75jhlocRg6Xe",
                Version: "1.40", Language: "de", Salt: "HJtlubisvxiJxss", AddMicMac: true),
            ["salzburg"] = new("https://verkehrsauskunft.salzburg.gv.at/bin/mgate.exe", "wf7mcf9bv3nv8g5f",
                Version: "1.32", Language: "de"),
            ["sbahn-muenchen"] = new("https://s-bahn-muenchen.hafas.de/bin/540/mgate.exe", "d491MVVhz9ZZts23",
                "DB.R15.12.a", "1.34", Salt: "ggnvMVV8RTt67gh1", AddMicMac: true),
            ["sncb"] = new("https://www.belgianrail.be/jp/sncb-nmbs-routeplanner/mgate.exe", "sncb-mobi",
                Version: "1.21", Language: "fr"),
            ["stv"] = new("https://verkehrsauskunft.verbundlinie.at/bin/mgate.exe", "wf7mcf9bv3nv8g5f",
                "VAO.13", "1.32", "de"),
            ["svv"] = new("https://fahrplan.salzburg-verkehr.at/bin/mgate.exe", "wf7mcf9bv3nv8g5f", "VAO.11",
                "1.39", "de"),
            ["tpg"] = new("https://tpg-webapp.hafas.de/bin/mgate.exe", "9CZsdl5PqX8n5D6b", Version: "1.40", Language: "fr"),
            ["vbb"] = new("https://fahrinfo.vbb.de/bin/mgate.exe", "hafas-vbb-webapp", Version: "1.45", Language: "de"),
            ["vbn"] = new("https://fahrplaner.vbn.de/bin/mgate.exe", "kaoxIXLn03zCr2KR", Version: "1.42",
                Language: "de", Salt: "SP31mBufSyCLmNxp", AddMicMac: true),
            ["vkg"] = new("https://routenplaner.kaerntner-linien.at/bin/mgate.exe", "wf7mcf9bv3nv8g5f",
                Version: "1.39", Language: "de"),
            ["vmt"] = new("https://vmt.eks-prod-euc1.hafas.cloud/bin/mgate.exe", "web-vmt-qdr6c6y8s4cvfmfw",
                Version: "1.78", Language: "de", Salt: "7x8d3n2a5m1b3c6z", AddMicMac: true),
            ["vor"] = new("https://anachb.vor.at/bin/mgate.exe", "and20201hf7mcf9bv3nv8g5f", "VAO.11",
                "1.27", "de", "6633673735743766726667323938336A", AddMicMac: true, SaltIsHex: true, AuthType: "USER",
                User: "mobile", Password: "87a6f8ZbnBih32"),
            ["vos"] = new("https://fahrplan.vos.info/bin/mgate.exe", "PnYowCQP7Tp1V", Version: "1.42", Language: "de"),
            ["vrn"] = new("https://vrn.hafas.de/bin/mgate.exe", "p091VRNZz79KtUz5", "DB.R19.04.a",
                "1.34", "de"),
            ["vsn"] = new("https://fahrplaner.vsninfo.de/hafas/mgate.exe", "Mpf5UPC0DmzV8jkg", Version: "1.42",
                Language: "de", Salt: "SP31mBufSyCLmNxp", AddMicMac: true),
            ["vvt"] = new("https://smartride.vvt.at/bin/mgate.exe", "wf7mcf9bv3nv8g5f", Version: "1.39"),
            ["vvv"] = new("https://fahrplan.vmobil.at/bin/mgate.exe", "and20201hf7mcf9bv3nv8g5f", "VAO.11",
                "1.27", "de", "6633673735743766726667323938336A", AddMicMac: true, SaltIsHex: true, AuthType: "USER",
                User: "mobile"),
            ["zvv"] = new("https://online.fahrplan.zvv.ch/gate", "hf7mcf9bv3nv8g5f", "ZVV.2",
                "1.42", "de")
        };


    /// <summary>Gets the profile identifiers accepted by <see cref="Create"/>.</summary>
    public static IReadOnlyCollection<string> Names => Providers.Keys.ToArray();

    /// <summary>Creates a new profile for a built-in HAFAS provider.</summary>
    /// <param name="providerName">The case-insensitive provider identifier from <see cref="Names"/>.</param>
    /// <returns>A profile initialized with the provider's defaults.</returns>
    /// <exception cref="ArgumentException">The provider identifier is blank or unknown.</exception>
    public static HafasProfile Create(string providerName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerName);

        if (!Providers.TryGetValue(providerName, out Provider? provider))
        {
            throw new ArgumentException($"Unknown HAFAS provider '{providerName}'.", nameof(providerName));
        }

        string timeZoneId = providerName.ToLowerInvariant() switch
        {
            "irish-rail" => "Europe/Dublin",
            "bart" => "America/Los_Angeles",
            "cmta" or "dart" => "America/Chicago",
            "cfl" or "mobiliteit-lu" => "Europe/Luxembourg",
            "rejseplanen" => "Europe/Copenhagen",
            "sncb" => "Europe/Brussels",
            "pkp" => "Europe/Warsaw",
            "zvv" => "Europe/Zurich",
            "avv" or "bls" or "bvg" or "db" or "db-busradar-nrw" or "insa" or "invg" or "kvb" or "mobil-nrw" or "nahsh" or "nvv"
                or "rmv"
                or "rsag" or "saarfahrplan" or "sbahn-muenchen" or "tpg" or "vbb" or "vbn" or "vmt" or "vos" or "vrn"
                or "vsn" => "Europe/Berlin",
            _ => "Europe/Vienna"
        };

        string locale = timeZoneId switch
        {
            "America/Chicago" or "America/Los_Angeles" => "en-US",
            "Europe/Brussels" => "fr-BE",
            "Europe/Copenhagen" => "da-DK",
            "Europe/Dublin" => "en-IE",
            "Europe/Luxembourg" => "de-LU",
            "Europe/Vienna" => providerName.Equals("oebb", StringComparison.OrdinalIgnoreCase) ? "de-AT" : "at-DE",
            "Europe/Warsaw" => "pl-PL",
            "Europe/Zurich" => "de-CH",
            _ => "de-DE"
        };

        return new()
        {
            Endpoint = new(provider.Endpoint),
            ProviderName = providerName.ToLowerInvariant(),
            Language = provider.Language,
            TimeZoneId = timeZoneId,
            Locale = locale,
            Extension = provider.Extension,
            ProtocolVersion = provider.Version,
            RefreshJourneyUseOutReconL =
                !new[] {"irish-rail", "pkp", "sncb"}.Contains(providerName, StringComparer.OrdinalIgnoreCase),
            IsDbProfile = providerName.Equals("db", StringComparison.OrdinalIgnoreCase),
            SupportsRefreshJourney = !new[] {"irish-rail", "pkp"}.Contains(providerName, StringComparer.OrdinalIgnoreCase),
            SupportsRemarks = !new[] {"pkp", "vmt"}.Contains(providerName, StringComparer.OrdinalIgnoreCase),
            SupportsLines = !new[] {"db", "db-busradar-nrw"}.Contains(providerName, StringComparer.OrdinalIgnoreCase),
            SupportsTripDetails = TripProviders.Contains(providerName),
            SupportsRadar = RadarProviders.Contains(providerName),
            SupportsReachableFrom = ReachableProviders.Contains(providerName),
            SupportsJourneysFromTrip = providerName.Equals("db", StringComparison.OrdinalIgnoreCase),
            RemarksGetPolyline = !new[] {"avv", "cfl"}.Contains(providerName, StringComparer.OrdinalIgnoreCase),
            JourneysOutFrwd = !providerName.Equals("db-busradar-nrw", StringComparison.OrdinalIgnoreCase),
            JourneysWalkingSpeed = new[] {"bvg", "vbb"}.Contains(providerName, StringComparer.OrdinalIgnoreCase),
            RandomizeUserAgent = true,
            Salt = provider.Salt,
            SaltIsHex = provider.SaltIsHex,
            AddChecksum = provider.AddChecksum,
            AddMicMac = provider.AddMicMac,
            Products = GetProducts(providerName),
            Authentication = CreateAuthentication(provider),
            Client = CreateClient(Clients[providerName])
        };
    }

    private static JsonObject CreateAuthentication(Provider provider)
    {
        JsonObject auth = new() {["type"] = provider.AuthType, ["aid"] = provider.Aid};

        if (provider.User is not null)
        {
            auth["user"] = provider.User;
        }

        if (provider.Password is not null)
        {
            auth["pw"] = provider.Password;
        }

        return auth;
    }

    private static JsonObject CreateClient(ClientSettings settings)
    {
        JsonObject client = new() {["type"] = settings.Type, ["id"] = settings.Id};

        if (settings.Name is not null)
        {
            client["name"] = settings.Name;
        }

        if (settings.Version is not null)
        {
            client["v"] = settings.Version.DeepClone();
        }

        if (settings.Context is not null)
        {
            client["l"] = settings.Context;
        }

        return client;
    }

    private static IReadOnlyList<HafasProduct> GetProducts(string providerName)
    {
        return ProductCatalog.Value.TryGetValue(providerName, out List<HafasProduct>? products)
            ? products
            : Array.Empty<HafasProduct>();
    }

    private static Dictionary<string, List<HafasProduct>> LoadProductCatalog()
    {
        const string resourceName = "HafasSharp.P.product-catalog.json";

        using Stream stream = typeof(ProviderProfiles).Assembly.GetManifestResourceStream(resourceName)
                              ?? throw new InvalidOperationException($"Embedded product catalog '{resourceName}' was not found.");

        using JsonDocument document = JsonDocument.Parse(stream);
        Dictionary<string, List<HafasProduct>> catalog = new(StringComparer.OrdinalIgnoreCase);

        foreach (JsonProperty provider in document.RootElement.EnumerateObject())
        {
            List<HafasProduct> products = new();

            foreach (JsonElement item in provider.Value.EnumerateArray())
            {
                int[] bitmasks = item.GetProperty("bitmasks").EnumerateArray().Select(mask => mask.GetInt32()).ToArray();

                products.Add(new(item.GetProperty("id").GetString() ?? "", bitmasks,
                    item.GetProperty("isDefault").GetBoolean(), OptionalString(item, "mode"),
                    OptionalString(item, "name"), OptionalString(item, "shortName")));
            }

            catalog[provider.Name] = products;
        }

        return catalog;
    }

    private static string? OptionalString(JsonElement item, string property)
    {
        return item.TryGetProperty(property, out JsonElement value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    private sealed record Provider(
        string Endpoint,
        string Aid,
        string? Extension = null,
        string? Version = null,
        string Language = "en",
        string? Salt = null,
        bool AddChecksum = false,
        bool AddMicMac = false,
        bool SaltIsHex = false,
        string AuthType = "AID",
        string? User = null,
        string? Password = null);

    private sealed record ClientSettings(string Type, string Id, string? Name, JsonNode? Version = null, string? Context = null);
}