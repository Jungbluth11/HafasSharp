using System.Text.Json.Nodes;
using HafasSharp.Lib;
using HafasSharp.P;
using HafasSharp.Parse;
using NUnit.Framework;

namespace HafasSharp.Tests;

public class ParserEdgeTests
{
    private static JsonObject Object(string json)
    {
        return JsonNode.Parse(json)!.AsObject();
    }

    private static JsonArray ArrayOf(string json)
    {
        return JsonNode.Parse(json)!.AsArray();
    }

    [Test]
    public void BitmapCrossesLeapDayAndByteBoundary()
    {
        Dictionary<string, bool> days = ScheduledDays.Parse("8180", "20240228", "2024-03-15")!;

        Assert.That(days["2024-02-28"], Is.True);
        Assert.That(days["2024-02-29"], Is.False);
        Assert.That(days["2024-03-06"], Is.True);
        Assert.That(days["2024-03-07"], Is.True);
        Assert.That(days["2024-03-08"], Is.False);
        Assert.That(ScheduledDays.Parse(null, null, null), Is.Null);
        Assert.Throws<FormatException>(() => ScheduledDays.Parse("80", "20230229", "20230301"));
    }

    [Test]
    public void PolylineDecodesSignedDeltasAndRejectsTruncation()
    {
        (double Latitude, double Longitude)[] points = Polyline.Decode("_p~iF~ps|U_ulLnnqC_mqNvxq`@");

        Assert.That(points, Has.Length.EqualTo(3));
        Assert.That(points[0], Is.EqualTo((38.5, -120.2)));
        Assert.That(points[2], Is.EqualTo((43.252, -126.453)));
        Assert.That(Polyline.Parse("??")?.Features, Has.Length.EqualTo(1));
        Assert.That(Polyline.Parse(""), Is.Null);
        Assert.Throws<FormatException>(() => Polyline.Decode("_"));
        Assert.Throws<FormatException>(() => Polyline.Decode("!#"));
        Assert.Throws<ArgumentNullException>(() => Polyline.Decode(null!));
    }

    [TestCase(0)]
    [TestCase(1)]
    public void PolylineKeepsLabelledPointWhenCoordinatesCoincide(int index)
    {
        JsonObject raw = Object("""
            {"crdEncYX":"????_p~iF~ps|U","ppLocRefL":[{"ppIdx":-1},{"ppIdx":10},{"ppIdx":0,"location":{"id":"a"}}]}
            """);
        raw["ppLocRefL"]![2]!["ppIdx"] = index;

        JsonArray features = Polyline.ParseJson(raw)!["features"]!.AsArray();

        Assert.That(features, Has.Count.EqualTo(2));
        Assert.That(features[0]!["properties"]!["id"]!.ToString(), Is.EqualTo("a"));
        Assert.That(Polyline.Parse(raw)?.Features, Has.Length.EqualTo(2));
    }

    [TestCase("BB", "https://example.org", "stop-website")]
    [TestCase("IF", "de:123", "stop-dhid")]
    [TestCase("OZ", "VBB", "transit-authority")]
    [TestCase("TW", "$Berlin", "local-fare-zone")]
    [TestCase("TW", "#db:123", "foreign-id")]
    [TestCase("other", "Other", "hint")]
    public void HintCodesSelectTheExpectedType(string code, string text, string expected)
    {
        JsonObject raw = new() {["type"] = "I", ["code"] = code, ["txtN"] = text};

        Assert.That(Hint.Parse(raw)?.Type, Is.EqualTo(expected));
    }

    [Test]
    public void LocationHintsPreserveExistingIds()
    {
        JsonObject raw = Object("""
            {"hints":[{"type":"stop-dhid","text":"de:123"},{"type":"transit-authority","text":"VBB"},
            {"type":"foreign-id","text":"db:123"},{"type":"foreign-id","text":"invalid"}],
            "remarkRefs":[{"hint":{"type":"foreign-id","text":"other:456"},"tagL":["RES_LOC_TEST"]}]}
            """);

        raw["type"] = "S";
        JsonObject response = new() {["common"] = new JsonObject {["locL"] = new JsonArray(raw)}};
        JsonObject stop = Common.ParseJson(response, ProviderProfiles.Create("bvg"))["locations"]![0]!.AsObject();

        Assert.That(stop["transitAuthority"]?.ToString(), Is.EqualTo("VBB"));
        Assert.That(stop["ids"]?["dhid"]?.ToString(), Is.EqualTo("de:123"));
        Assert.That(stop["ids"]?["db"]?.ToString(), Is.EqualTo("123"));
    }

    [Test]
    public void WarningResolvesOnlyValidReferencesAndNormalizesBreaks()
    {
        JsonObject raw = Object("""
            {"hid":"w","head":"A<br/>B","text":"Details","prod":1,"comp":"Rail","cat":"work",
             "sDate":"20240229","sTime":"100000","eDate":"20240301","eTime":"105000",
             "lModDate":"20240228","lModTime":"120000","fromLocations":[{"id":"a"}],"toLocations":[{"id":"b"}],
             "catRefL":[0,3,-1],"edgeRefL":[0,-1],"eventRefL":[0,2],"affProdRefL":[0,9]}
            """);
        JsonObject response = Object("""
            {"common":{"himMsgCatL":[{"id":"works"}],"himMsgEdgeL":[{"fromLocations":[{"id":"a"}],"toLocation":{"id":"b"}}],
             "himMsgEventL":[{"fDate":"20240229","tDate":"20240301","tTime":"120000"}],
             "prodL":[{"line":{"id":"u5","name":"U5"}}]}}
            """);
        HafasProfile profile = ProviderProfiles.Create("bvg");

        JsonObject parsed = Warning.ParseJson(raw, profile, response);

        Assert.That(parsed["summary"]!.ToString(), Is.EqualTo("A\nB"));
        Assert.That(parsed["categories"]!.AsArray(), Has.Count.EqualTo(1));
        Assert.That(parsed["edges"]![0]!["fromLocation"]!["id"]!.ToString(), Is.EqualTo("a"));
        Assert.That(parsed["events"]![0]!["start"]!.ToString(), Does.StartWith("2024-02-29"));
        Assert.That(Warning.Parse(raw, profile, response).Id, Is.EqualTo("w"));
    }

    [Test]
    public void PartialLegRemarksStayWithinTheirStopRange()
    {
        JsonObject leg = Object("""{"stopovers":[{"stop":{"id":"a"}},{"stop":{"id":"b"}},{"stop":{"id":"c"}}]}""");
        JsonArray refs = ArrayOf("""
            [{"hint":{"text":"all"}},{"warning":{"text":"local"},"fromLocation":{"id":"b"},"toLocation":{"id":"c"}},
             {"hint":{"text":"missing"},"fromLocation":{"id":"x"}}]
            """);

        FindRemarks.ApplyToLeg(leg, refs);

        Assert.That(leg["remarks"]!.AsArray(), Has.Count.EqualTo(1));
        Assert.That(leg["stopovers"]![0]!["remarks"], Is.Null);
        Assert.That(leg["stopovers"]![1]!["remarks"]![0]!["text"]!.ToString(), Is.EqualTo("local"));
        Assert.That(FindRemarks.Parse(refs), Has.Length.EqualTo(3));
        Assert.That(FindRemarks.Parsed(refs), Has.Length.EqualTo(3));
        Assert.That(FindRemarks.Parsed(null), Is.Empty);
    }

    [Test]
    public void ReferencesIgnoreUnknownTablesAndOutOfRangeIndexes()
    {
        JsonArray refs = ArrayOf("""[{"type":"REM","remX":0},{"type":"HIM","himX":0},{"type":"REM","remX":-1},{"type":"?"}]""");
        JsonArray hints = ArrayOf("""[{"text":"h"}]""");
        JsonArray warnings = ArrayOf("""[{"text":"w"}]""");

        (Models.Remark Remark, Models.RemarkReference Reference)[] pairs = FindRemarks.Resolve(refs, hints, warnings);

        Assert.That(pairs, Has.Length.EqualTo(2));
        Assert.That(pairs[0].Remark.Text, Is.EqualTo("h"));
        Assert.That(pairs[1].Remark.Text, Is.EqualTo("w"));
    }

    [Test]
    public void LegSliceCopiesBoundaryDataAndRejectsInvalidOrder()
    {
        JsonObject leg = Object("""
            {"stopovers":[{"stop":{"id":"a"}},{"stop":{"id":"b"},"origin":{"id":"b"},"departure":"2024-01-01T10:00:00Z"},
              {"stop":{"id":"c"},"arrival":"2024-01-01T11:00:00Z"}]}
            """);
        JsonObject a = new() {["id"] = "a"};
        JsonObject b = new() {["id"] = "b"};
        JsonObject c = new() {["id"] = "c"};
        JsonObject missing = new() {["id"] = "missing"};

        Models.Leg slice = SliceLeg.Parse(leg, b, c);

        Assert.That(slice.Stopovers, Has.Length.EqualTo(2));
        Assert.That(slice.Origin?.Id, Is.EqualTo("b"));
        Assert.That(SliceLeg.Parse(leg, a, c).Stopovers, Has.Length.EqualTo(3));
        Assert.Throws<ArgumentException>(() => SliceLeg.Parse(leg, c, a));
        Assert.Throws<ArgumentException>(() => SliceLeg.Parse(leg, missing, a));
        Assert.Throws<ArgumentException>(() => SliceLeg.Parse(leg, a, missing));
        Assert.Throws<InvalidOperationException>(() => SliceLeg.Parse(new(), a, b));
        Assert.That(leg["stopovers"]!.AsArray(), Has.Count.EqualTo(3));
    }

    [Test]
    public void InvalidDatesFailAndOvernightTimesRollForward()
    {
        Assert.Throws<FormatException>(() => DateTimeParser.Parse("20240230", "120000"));
        Assert.Throws<FormatException>(() => Journey.Parse(new()));
        Assert.That(DateTimeParser.ParseUnixMilliseconds("19700101", "1000000", TimeZoneInfo.Utc), Is.EqualTo(86400000));
    }

    [Test]
    public void ZeroProductMaskDisablesEveryProduct()
    {
        HafasProfile profile = ProviderProfiles.Create("db");

        Assert.That(ProductsBitmask.Parse(profile, 0).Values, Is.All.False);
        Assert.That(ProductsBitmask.Parse(profile, -1).Values, Does.Contain(true));
    }
    [Test]
    public void WarningIgnoresMissingAndCorruptTables()
    {
        JsonObject raw = Object("""
            {"hid":"w","comp":false,"cat":0,"prod":"invalid","sDate":"","sTime":"100000",
             "catRefL":[-1,0,null,1],"edgeRefL":[0,1],"eventRefL":[null,0,1],"affProdRefL":[0,1,2,"bad",null,99]}
            """);
        JsonObject response = Object("""
            {"common":{"himMsgCatL":[null,{}],"himMsgEdgeL":[null,{"fromLocations":[],"toLocation":{"id":"to"}}],
            "himMsgEventL":[{},{"fDate":"20241231","fTime":"235959","tDate":"20250101","tTime":"000001",
            "fromLocations":[{"id":"a"}],"toLocations":[{"id":"b"}],"sectionNums":[1]}],
            "prodL":[null,{"name":"U2","cls":1},{}]}}
            """);
        HafasProfile profile = ProviderProfiles.Create("bvg");

        JsonObject parsed = Warning.ParseJson(raw, profile, response);

        Assert.That(parsed["company"], Is.Null);
        Assert.That(parsed["edges"]![0]!["toLocation"]!["id"]!.ToString(), Is.EqualTo("to"));
        Assert.That(parsed["events"]![0]!["start"], Is.Null);
        Assert.That(parsed["events"]![1]!["end"]!.ToString(), Does.StartWith("2025-01-01"));
        Assert.That(parsed["affectedLines"]![0]!["name"]!.ToString(), Is.EqualTo("U2"));
        Assert.That(Warning.ParseJson(raw, profile)["events"], Is.Null);
        Assert.That(Warning.ParseJson(raw, profile, new() {["common"] = new JsonObject()})["categories"], Is.Null);
    }

    [Test]
    public void ReferenceTagsSelectOnlyLocationSpecificHints()
    {
        JsonObject response = Object("""
            {"common":{"locL":[{"type":"S","extId":"123","globalIdL":[{},{"type":"A","id":"de:test"}],
            "remarkRefs":[{},{"hint":{}},{"hint":{},"tagL":[null,"OTHER"]},
            {"hint":{"type":"foreign-id","text":"NULL:skip"},"tagL":["RES_LOC"]},
            {"hint":{"type":"foreign-id","text":":empty"},"tagL":["RES_LOC"]},
            {"hint":{"type":"foreign-id","text":"via:42"},"tagL":["RES_LOC_OTHER"]},
            {"hint":{"type":"foreign-id","text":"wrong:7"},"tagL":["OTHER"]},
            {"hint":{"type":"stop-dhid","text":"DE:1"},"tagL":["RES_LOC"]}]}]}}
            """);

        JsonNode ids = Common.ParseJson(response, ProviderProfiles.Create("bvg"))["locations"]![0]!["ids"]!;

        Assert.That(ids["via"]?.ToString(), Is.EqualTo("42"));
        Assert.That(ids["wrong"], Is.Null);
        Assert.That(ids["NULL"], Is.Null);
        Assert.That(ids["dhid"]?.ToString(), Is.EqualTo("DE:1"));
    }

    [TestCase("A", "cancel", "cancelled")]
    [TestCase("A", "himWarn", "disturbance")]
    [TestCase("I", "unknown", null)]
    public void HintWithoutExplicitCodeUsesIcon(string type, string icon, string? code)
    {
        JsonObject raw = new() {["type"] = type, ["icon"] = new JsonObject {["type"] = icon}, ["txtN"] = "Message"};

        Assert.That(Hint.Parse(raw)?.Code, Is.EqualTo(code));
    }

    [Test]
    public void InvalidReferenceShapesDoNotChangeTheLeg()
    {
        JsonObject leg = Object("""{"stopovers":[null,{},{"stop":{"station":{"id":"a"}}},{"stop":{"id":"b"}}]}""");
        JsonArray references = ArrayOf("""
            [null,{},{"hint":{"text":"backwards"},"fromLocation":{"id":"b"},"toLocation":{"id":"a"}},
             {"warning":{"text":"local"},"fromLocation":{"station":{"id":"a"}},"toLocation":{"id":"b"}}]
            """);

        FindRemarks.ApplyToLeg(leg, references);
        FindRemarks.ApplyToLeg(leg, null);

        Assert.That(leg["remarks"], Is.Null);
        Assert.That(leg["stopovers"]![2]!["remarks"]!.AsArray(), Has.Count.EqualTo(1));
        Assert.That(FindRemarks.Resolve(null, null, null), Is.Empty);
    }

    [Test]
    public void TruncatedIdentifierAndMissingCoordinatesAreSafe()
    {
        JsonObject raw = Object("""
            {"type":"S","lid":"bad@=invalid@L=00042@X=12000000@Y=50500000@","meta":false,"pCls":"bad",
             "name":"Test","gidL":[null,"invalid","A×de:abc"]}
            """);

        JsonObject station = Location.ParseJson(raw, ProviderProfiles.Create("db"));

        Assert.That(station["id"]?.ToString(), Is.EqualTo("42"));
        Assert.That(station["location"]!["latitude"]!.GetValue<double>(), Is.EqualTo(50.5));
        Assert.That(Location.ParseJson(new() {["type"] = "P", ["crd"] = new JsonObject {["x"] = "bad"}})["latitude"], Is.Null);
    }
}
