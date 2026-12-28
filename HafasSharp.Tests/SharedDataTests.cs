using System.Text.Json.Nodes;
using HafasSharp.Lib;
using HafasSharp.P;
using HafasSharp.Parse;
using NUnit.Framework;

namespace HafasSharp.Tests;

public class SharedDataTests
{
    private static JsonObject Read(string text)
    {
        return JsonNode.Parse(text)!.AsObject();
    }

    [Test]
    public void SharedTablesResolveMixedReferencesAndSkipInvalidIndexes()
    {
        JsonObject response = Read("""
            {"common":{
                "opL":[{"name":" City Rail "},{}],"icoL":[{"res":"train","txt":"Rail","fg":"white","bg":"blue"}],
                "prodL":[{"name":"U5","cls":2,"oprX":0,"icoX":0,"prodCtx":{"lineId":"U 5","admin":"A","catOut":" U "}}],
                "locL":[{"type":"S","extId":"123","name":"Centre","stopLocL":[1,-1],"pRefL":[0,9]},
                        {"type":"S","extId":"456","name":"Platform","mMastLocX":0}],
                "remL":[{"type":"A","code":"wifi","txtN":"Wifi"}],"himL":[{"hid":"w","head":"Work"}],
                "polyL":[{"crdEncYX":"??"}]},
             "items":[{"prodX":0,"locX":1,"fLocX":[0,-1],"tLocX":[1,99],"rRefL":[0,4],
             "polyXL":[-1,0],"msgL":[{"type":"REM","remX":0},{"type":"HIM","himX":0},{"type":"?","remX":0},
             {"type":"HIM","himX":9}]},{"locX":99,"polyXL":"invalid"}]}
            """);
        JsonNode item = response["items"]![0]!;

        JsonObject common = Common.ParseJson(response, ProviderProfiles.Create("bvg"), true);

        Assert.That(item["location"]!["station"]!["name"]!.ToString(), Is.EqualTo("Centre"));
        Assert.That(item["line"]!["operator"]!["id"]!.ToString(), Is.EqualTo("city-rail"));
        Assert.That(item["remarkRefs"]!.AsArray(), Has.Count.EqualTo(2));
        Assert.That(item["polyline"]!["features"]!.AsArray(), Has.Count.EqualTo(1));
        Assert.That(response["items"]![1]!["location"], Is.Null);
        Assert.That(common["locations"]![0]!["type"]!.ToString(), Is.EqualTo("station"));
    }

    [Test]
    public void IconsAndOperatorsDistinguishAbsentAndNamedRecords()
    {
        JsonObject icon = new() {["res"] = "warning", ["txt"] = "Alert", ["fg"] = "red", ["bg"] = "white"};

        Assert.That(Icon.Parse(icon)?.Title, Is.EqualTo("Alert"));
        Assert.That(Icon.Parse(new() {["res"] = "Empty"}), Is.Null);
        Assert.That(Icon.Parse(null), Is.Null);
        Assert.That(Operator.Parse(new() {["name"] = "  Bus + Rail  "})?.Id, Is.EqualTo("bus-rail"));
        Assert.That(Operator.Parse(new() {["name"] = "   "}), Is.Null);
        Assert.That(Operator.Parse(null), Is.Null);
    }

    [Test]
    public void ProviderLineNamesUsePublicNames()
    {
        JsonObject raw = Read("""
            {"name":"Bus 123","product":"bus","nameS":"123","addName":"Express","cls":1,
             "prodCtx":{"lineId":"L 1","num":"123","admin":"DB","catOut":" Bus "}}
            """);

        Assert.That(Line.Parse(raw, ProviderProfiles.Create("db"))?.Name, Is.EqualTo("Express"));
        Assert.That(Line.Parse(raw, ProviderProfiles.Create("vbb"))?.Name, Is.EqualTo("123"));
        raw["name"] = "S2 123";
        raw.Remove("addName");
        Assert.That(Line.Parse(raw, ProviderProfiles.Create("sncb"))?.Name, Is.EqualTo("S2"));
        Assert.That(Line.Parse(null), Is.Null);
    }

    [Test]
    public void RegionalLocationHooksHandleMissingData()
    {
        JsonObject stop = Read("""
            {"type":"stop","name":"-Central-","id":"00123","lines":[{},{"id":"a","name":"U1"}],
             "location":{"latitude":52,"longitude":13}}
            """);

        P.Pkp.Parsing.FixLocation(stop);
        P.Nahsh.Parsing.FixLocation(stop);

        Assert.That(stop["name"]!.ToString(), Is.EqualTo("Central"));
        Assert.That(stop["lines"]!.AsArray(), Has.Count.EqualTo(1));
        Assert.That(stop["id"]!.ToString(), Is.EqualTo("123"));
        Assert.That(P.Oebb.Parsing.FixWeirdPoi(stop).Poi, Is.True);
        stop["id"] = "1234567";
        Assert.That(P.Oebb.Parsing.FixWeirdPoi(stop).Type, Is.EqualTo("stop"));
        Assert.That(Nearby.Parse(new() {["type"] = "S", ["dist"] = 123}).Distance, Is.EqualTo(123));
    }

    [TestCase("Ringbahn S41", true, "⟳")]
    [TestCase("ringbahn s 42", false, "⟲")]
    public void CircularServiceUsesDirectionSpecificArrow(string direction, bool departure, string expected)
    {
        string key = departure ? "direction" : "provenance";
        JsonObject entry = new() {["line"] = new JsonObject {["product"] = "suburban"}, [key] = direction};

        P.Bvg.Parsing.RenameRingbahn(entry, departure);

        Assert.That(entry[key]!.ToString(), Does.EndWith(expected));
    }

    [Test]
    public void InvalidProfilesFailBeforeSendingRequests()
    {
        Uri endpoint = new("https://example.invalid/");
        HafasProfile valid = DefaultProfile.Create(endpoint);
        HafasProduct product = ProviderProfiles.Create("db").Products[0];

        ValidateProfile.Validate(valid);
        Assert.Throws<ArgumentException>(() => ValidateProfile.Validate(new() {Endpoint = new("file:///example")}));
        Assert.Throws<ArgumentException>(() => ValidateProfile.Validate(new() {Endpoint = endpoint, AddChecksum = true}));
        Assert.Throws<ArgumentException>(() => ValidateProfile.Validate(new() {Endpoint = endpoint, Products = [product, product]}));
        Assert.Throws<ArgumentException>(() => ValidateProfile.Validate(new() {Endpoint = endpoint,
            Products = [product with {Id = " "}]}));
        Assert.Throws<ArgumentException>(() => ValidateProfile.Validate(new() {Endpoint = endpoint,
            Products = [product with {Bitmasks = [0]}]}));
        Assert.Throws<ArgumentException>(() => new HafasClient(valid, " "));
    }

    [Test]
    public void TripUsesStopIndexesAndWholeRouteServiceDays()
    {
        JsonObject raw = Read("""
            {"jid":"t","date":"20240229","stopL":[{"idx":1,"aTimeS":"101000","location":{"id":"b"}},
             {"idx":0,"dTimeS":"100000","location":{"id":"a"}}],
             "sDaysL":[{"fLocIdx":0,"tLocIdx":1,"sDaysB":"80"}]}
            """);

        JsonObject trip = Trip.ParseJson(raw, TimeZoneInfo.Utc, includeScheduledDays: true, timetableStart: "20240229",
            timetableEnd: "20240307", includeStopovers: true);

        Assert.That(trip["scheduledDays"]!["2024-02-29"]!.GetValue<bool>(), Is.True);
        Assert.That(trip["origin"]!["id"]!.ToString(), Is.EqualTo("a"));
        Assert.That(trip["destination"]!["id"]!.ToString(), Is.EqualTo("b"));
    }

    [Test]
    public void CancelledBoardFiltersPassingStopsAndPreservesLocation()
    {
        JsonObject raw = Read("""
            {"date":"20240229","jid":"x","stbStop":{"dTimeS":"100000","dTimeR":"100100","dCncl":true,"location":{"id":"a"}},
             "stopL":[{"dInS":false,"aOutS":false},{"location":{"id":"a"},"aPlatfS":"1","aPlatfR":"2","aTimeS":"100000",
             "aTimeR":"100100","dTimeS":"100200","dTimeR":"100300","dPlatfR":"3","isAdd":true}],
             "prodL":[{"tLocX":0}],"pos":{"x":13000000,"y":52000000},"hints":[{"text":"notice"}],
             "remarkRefs":[{"hint":{"text":"extra"}}]}
            """);
        JsonArray locations = new(new JsonObject {["id"] = "b"});

        JsonObject parsed = Departure.ParseJson(raw, TimeZoneInfo.Utc, true, true, locations);

        Assert.That(parsed["cancelled"]!.GetValue<bool>(), Is.True);
        Assert.That(parsed["when"], Is.Null);
        Assert.That(parsed["currentTripPosition"], Is.Not.Null);
        Assert.That(parsed["nextStopovers"]!.AsArray(), Has.Count.EqualTo(1));
    }
}
