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
        var parsed = Common.Parse(response, profile);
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

        Assert.That(JsonNode.DeepEquals(ProductsFilter.Format(profile, selection), fixture["expected"]), Is.True);
    }

    public static IEnumerable<TestCaseData> ParserCases() => Cases("parser-cases.json");

    public static IEnumerable<TestCaseData> FormatterCases() => Cases("formatter-cases.json");

    private static IEnumerable<TestCaseData> Cases(string path) => ProviderProfileTests.ReadFixture(path).OfType<JsonObject>()
        .Select(row => new TestCaseData(row).SetArgDisplayNames(row["name"]!.GetValue<string>()));
}
