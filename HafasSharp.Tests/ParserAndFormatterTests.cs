using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Format;
using HafasSharp.P;
using HafasSharp.Parse;
using NUnit.Framework;

namespace HafasSharp.Tests;

public class ParserAndFormatterTests
{
    [TestCaseSource(nameof(ParserCases))]
    public void CommonParsesProviderSpecificRecords(JsonObject fixture)
    {
        var profile = ProviderProfiles.Create(fixture["provider"]!.GetValue<string>());
        var response = new JsonObject {["common"] = fixture["common"]!.DeepClone()};
        var parsed = Common.ParseJson(response, profile);
        var item = parsed[fixture["table"]!.GetValue<string>()]![0]!.AsObject();
        foreach (var (key, value) in fixture["expected"]!.AsObject())
        {
            Assert.That(item.ContainsKey(key), Is.True, key);
            Assert.That(JsonNode.DeepEquals(item[key], value), Is.True, $"{key}: {item[key]}");
        }
    }

    [TestCaseSource(nameof(FormatterCases))]
    public void ProductFiltersCombineDefaultAndSelectedBitmasks(JsonObject fixture)
    {
        var profile = new HafasProfile
        {
            Endpoint = new Uri("https://example.invalid"),
            Products = [new("train", [1, 2], true), new("bus", [4], true), new("tram", [8, 32], false)]
        };
        var selection = fixture["selection"]!.AsObject().ToDictionary(field => field.Key, field => field.Value!.GetValue<bool>());

        Assert.That(JsonNode.DeepEquals(ProductsFilter.FormatJson(profile, selection), fixture["expected"]), Is.True);
    }

    [Test]
    public void StationUsesStructByDefault()
    {
        Models.RequestLocation station = Station.Format("123");
        Models.RequestLocation explicitStation = Station.Format("123", format: ResultFormat.Struct);
        JsonObject json = Station.FormatJson("123");

        Assert.That(station, Is.EqualTo(explicitStation));
        Assert.That(station.Lid, Is.EqualTo(json["lid"]!.GetValue<string>()));
    }

    [TestCaseSource(nameof(ParserCases))]
    public void TypedCommonPreservesProviderFields(JsonObject fixture)
    {
        HafasProfile profile = ProviderProfiles.Create(fixture["provider"]!.GetValue<string>());
        JsonObject response = new() {["common"] = fixture["common"]!.DeepClone()};
        Models.CommonData common = Common.Parse(response, profile);
        JsonSerializerOptions options = new(JsonSerializerOptions.Web)
        {
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        JsonNode parsed = JsonSerializer.SerializeToNode(common, options)!;
        JsonObject item = parsed[fixture["table"]!.GetValue<string>()]![0]!.AsObject();

        foreach ((string key, JsonNode? value) in fixture["expected"]!.AsObject())
        {
            Assert.That(item.ContainsKey(key), Is.True, key);
            Assert.That(JsonNode.DeepEquals(item[key], value), Is.True, key);
        }
    }

    [Test]
    public void NestedStopsKeepUnknownProviderValues()
    {
        JsonObject response = JsonNode.Parse("""
            {"svcResL":[{"err":"OK","res":{"journeys":[{"legs":[{"origin":{"id":"1","custom":{"values":[42,null]}}}]}]}}]}
            """)!.AsObject();

        Models.JourneysResult result = JsonSerializer.Deserialize<Models.JourneysResult>(
            Lib.Request.ParseResponseJson(response), JsonSerializerOptions.Web);
        Models.IProviderData origin = result.Journeys![0].Legs![0].Origin!.Value;

        Assert.That(origin.ProviderFields!["custom"].GetProperty("values")[0].GetInt32(), Is.EqualTo(42));
        Assert.That(origin.ProviderFields.ContainsKey("id"), Is.False);
    }

    [Test]
    public void StationDetailsExposeProviderProperties()
    {
        JsonArray fixtures = ProviderProfileTests.ReadFixture("parser-cases.json");
        JsonObject db = fixtures.OfType<JsonObject>().First(row => row["expected"]?["facilities"] is not null);
        JsonObject bvg = fixtures.OfType<JsonObject>().First(row => row["expected"]?["stationDHID"] is not null);

        Models.IStationDetails station = Common.Parse(new() {["common"] = db["common"]!.DeepClone()},
            ProviderProfiles.Create("db")).Locations![0]!.Value;

        Models.Stop berlin = Common.Parse(new() {["common"] = bvg["common"]!.DeepClone()},
            ProviderProfiles.Create("bvg")).Locations![0]!.Value;

        Assert.That(station.Facilities?.Toilets?.Available, Is.False);
        Assert.That(station.ReisezentrumOpeningHours?.Montag, Is.EqualTo("08:00–18:00"));
        Assert.That(berlin.StationDhid, Is.EqualTo("de:11000:900100001"));
    }

    [Test]
    public void JourneyHooksExposeTypedFaresAndOccupancy()
    {
        JsonObject raw = JsonNode.Parse("""
            {"trfRes":{"fareSetL":[{"fareL":[{"buttonText":"Saver","price":{"amount":1250}}]}]}}
            """)!.AsObject();

        JsonObject parsed = JsonNode.Parse("""
            {"legs":[{"tripId":"test","remarks":[{"code":"text.occup.jny.max.13"}]}]}
            """)!.AsObject();

        P.Db.JourneyParsing.AddFareDetails(parsed, raw);
        P.Bvg.Parsing.ApplyJourneyHooks(parsed);
        Models.Journey journey = JsonSerializer.Deserialize<Models.Journey>(parsed, JsonSerializerOptions.Web);

        Assert.That(journey.Price?.Amount, Is.EqualTo(12.50m));
        Assert.That(journey.Tickets![0].Name, Is.EqualTo("Saver"));
        Assert.That(journey.Legs![0].Occupancy, Is.EqualTo("high"));
    }

    public static IEnumerable<TestCaseData> ParserCases() => Cases("parser-cases.json");

    public static IEnumerable<TestCaseData> FormatterCases() => Cases("formatter-cases.json");

    private static IEnumerable<TestCaseData> Cases(string path) => ProviderProfileTests.ReadFixture(path).OfType<JsonObject>()
        .Select(row => new TestCaseData(row).SetArgDisplayNames(row["name"]!.GetValue<string>()));
}
