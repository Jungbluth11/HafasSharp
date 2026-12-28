using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp;
using HafasSharp.P;
using HafasSharp.Parse;

if (args.Length is < 2 or > 3)
{
    Console.Error.WriteLine("Usage: HafasSharp.FixtureCompare <provider|db-netz-test|bvg-arrivals> <raw-response-fixture.json> [warning-id]");
    return 2;
}

var profileName = args[0];
var fixturePath = Path.GetFullPath(args[1]);
var response = JsonNode.Parse(await File.ReadAllTextAsync(fixturePath)) as JsonObject;

if (response is null)
{
    Console.Error.WriteLine($"Fixture '{fixturePath}' must contain a JSON object.");
    return 2;
}

if (profileName == "bvg-arrivals")
{
    var serviceResponse = new JsonObject
    {
        ["svcResL"] = new JsonArray(new JsonObject
        {
            ["err"] = "OK",
            ["res"] = response.DeepClone()
        })
    };
    using var httpClient = new HttpClient(new FixtureHttpMessageHandler(serviceResponse.ToJsonString()));
    using var client = new global::HafasSharp.HafasClient(
        ProviderProfiles.Create("bvg"), "hafas-client fixture compare", httpClient);
    var parsedBoard = await client.ArrivalsJsonAsync("900110004",
        when: new DateTimeOffset(2021, 10, 28, 10, 35, 0, TimeSpan.FromHours(2)),
        durationMinutes: 10, remarks: true, includeRelatedStations: true, stopovers: true,
        products: new Dictionary<string, bool>(), linesOfStops: true).ConfigureAwait(false);

    Console.OutputEncoding = Encoding.UTF8;
    Console.WriteLine((parsedBoard?["arrivals"] as JsonArray ?? new JsonArray())
        .ToJsonString(new JsonSerializerOptions {WriteIndented = true}));
    return 0;
}

HafasProfile profile = profileName switch
{
    "db-netz-test" => CreateDbNetzTestProfile(),
    _ => ProviderProfiles.Create(profileName)
};
var parsedCommon = Common.ParseJson(response, profile);

var remarks = new JsonArray();

if (response["msgL"] is JsonArray rawRemarks)
{
    foreach (var rawRemark in rawRemarks.OfType<JsonObject>())
    {
        remarks.Add(Warning.ParseJson(rawRemark, profile, response));
    }
}
else if (parsedCommon["warnings"] is JsonArray commonWarnings)
{
    foreach (var warning in commonWarnings.OfType<JsonObject>())
    {
        remarks.Add(warning.DeepClone());
    }
}

if (args.Length == 3)
{
    var warningId = args[2];
    var filteredRemarks = new JsonArray();

    foreach (var warning in remarks.OfType<JsonObject>().Where(warning => warning["id"]?.ToString() == warningId))
    {
        filteredRemarks.Add(warning.DeepClone());
    }

    remarks = filteredRemarks;
}

var jsonOptions = new JsonSerializerOptions {WriteIndented = true};
Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine(remarks.ToJsonString(jsonOptions));
return 0;

static HafasProfile CreateDbNetzTestProfile()
{
    return new HafasProfile
    {
        Endpoint = new Uri("https://example.invalid"),
        Locale = "de-DE",
        TimeZoneId = "Europe/Berlin",
        Products =
        [
            new("a", [1, 2, 4, 8], false, Name: "A"),
            new("b", [16, 32, 64, 128], false, Name: "B"),
            new("c", [256, 512], false, Name: "C")
        ]
    };
}

internal sealed class FixtureHttpMessageHandler(string responseJson) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(responseJson, Encoding.UTF8, "application/json")
        };

        return Task.FromResult(response);
    }
}
