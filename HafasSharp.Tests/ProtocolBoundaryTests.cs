using System.Text.Json.Nodes;
using HafasSharp.Lib;
using HafasSharp.Parse;
using NUnit.Framework;

namespace HafasSharp.Tests;

public class ProtocolBoundaryTests
{
    [TestCase("AUTH", typeof(HafasAccessDeniedException))]
    [TestCase("R5000", typeof(HafasAccessDeniedException))]
    [TestCase("METHOD_NA", typeof(HafasServerException))]
    [TestCase("R0007", typeof(HafasServerException))]
    [TestCase("S1", typeof(HafasServerException))]
    [TestCase("PROBLEMS", typeof(HafasServerException))]
    [TestCase("H410", typeof(HafasServerException))]
    [TestCase("H899", typeof(HafasServerException))]
    [TestCase("H900", typeof(HafasServerException))]
    [TestCase("H9230", typeof(HafasServerException))]
    [TestCase("H9250", typeof(HafasServerException))]
    [TestCase("SQ001", typeof(HafasServerException))]
    [TestCase("TI001", typeof(HafasServerException))]
    [TestCase("LOCATION", typeof(HafasNotFoundException))]
    [TestCase("NO_MATCH", typeof(HafasNotFoundException))]
    [TestCase("H890", typeof(HafasNotFoundException))]
    [TestCase("H891", typeof(HafasNotFoundException))]
    [TestCase("H9220", typeof(HafasNotFoundException))]
    [TestCase("H9240", typeof(HafasNotFoundException))]
    [TestCase("SQ005", typeof(HafasNotFoundException))]
    [TestCase("R0001", typeof(HafasInvalidRequestException))]
    [TestCase("R0002", typeof(HafasInvalidRequestException))]
    [TestCase("PARAMETER", typeof(HafasInvalidRequestException))]
    [TestCase("H390", typeof(HafasInvalidRequestException))]
    [TestCase("H455", typeof(HafasInvalidRequestException))]
    [TestCase("H460", typeof(HafasInvalidRequestException))]
    [TestCase("H500", typeof(HafasInvalidRequestException))]
    [TestCase("H892", typeof(HafasInvalidRequestException))]
    [TestCase("H895", typeof(HafasInvalidRequestException))]
    [TestCase("H9260", typeof(HafasInvalidRequestException))]
    [TestCase("H9280", typeof(HafasInvalidRequestException))]
    [TestCase("H9300", typeof(HafasInvalidRequestException))]
    [TestCase("H9320", typeof(HafasInvalidRequestException))]
    [TestCase("H9360", typeof(HafasInvalidRequestException))]
    [TestCase("H9380", typeof(HafasInvalidRequestException))]
    public void EnvelopeErrorsKeepTheirCodesAndExceptionTypes(string code, Type type)
    {
        JsonObject envelope = new() {["err"] = code, ["id"] = "case", ["errTxt"] = "Failure", ["errTxtOut"] = "Detail"};

        HafasException? error = (HafasException?) Assert.Throws(type, () => Request.ParseResponse(envelope));

        Assert.That(error?.HafasCode, Is.EqualTo(code));
        Assert.That(error?.HafasResponseId, Is.EqualTo("case"));
        Assert.That(error?.HafasDescription, Is.EqualTo("Detail"));
    }

    [TestCase("[]")]
    [TestCase("{}")]
    [TestCase("""{"svcResL":[]}""")]
    [TestCase("""{"svcResL":[null]}""")]
    [TestCase("""{"svcResL":[{"errTxt":"failed"}]}""")]
    public void IncompleteEnvelopesFailWithProtocolException(string json)
    {
        JsonNode node = JsonNode.Parse(json)!;

        Assert.Throws<HafasException>(() => Request.ParseResponse(node));
    }

    [TestCase("M", "status")]
    [TestCase("L", "status")]
    [TestCase("A", "hint")]
    [TestCase("D", "status")]
    [TestCase("U", "status")]
    [TestCase("R", "status")]
    [TestCase("N", "status")]
    [TestCase("Y", "status")]
    [TestCase("Q", "status")]
    [TestCase("P", "status")]
    [TestCase("unknown", null)]
    public void HintTypesWithoutCodeUseIconFallbacks(string type, string? expected)
    {
        JsonObject raw = new()
        {
            ["type"] = type, ["icon"] = new JsonObject {["type"] = "cancel"}, ["txtN"] = "Cancelled", ["jid"] = "test"
        };

        Assert.That(Hint.Parse(raw)?.Type, Is.EqualTo(expected));
    }

    [Test]
    public void MissingPlatformsAndCancelledEventsDoNotInventDepartures()
    {
        JsonObject raw = JsonNode.Parse("""
            {"aTimeS":"100000","aTimeR":"100200","dTimeS":"101000","dTimeR":"101300",
             "aPlatfS":"1","aPlatfR":"2","dPlatfS":"3","dPlatfR":"4","dInS":false,"aOutS":false,
             "isAdd":true,"locX":0,"remarkRefs":[{"hint":{"text":"warning"}}]}
            """)!.AsObject();
        JsonArray locations = new(new JsonObject {["type"] = "S", ["extId"] = "42"});

        JsonObject parsed = Stopover.ParseJson(raw, "20240229", TimeZoneInfo.Utc, locations, true);

        Assert.That(parsed["arrivalDelay"]!.GetValue<int>(), Is.EqualTo(120));
        Assert.That(parsed["departureDelay"]!.GetValue<int>(), Is.EqualTo(180));
        Assert.That(parsed["passBy"]!.GetValue<bool>(), Is.True);
        Assert.That(parsed["additional"]!.GetValue<bool>(), Is.True);
        Assert.That(parsed["remarks"]!.AsArray(), Has.Count.EqualTo(1));
        raw["dCncl"] = true;
        Assert.That(Stopover.Parse(raw, "20240229", TimeZoneInfo.Utc).Cancelled, Is.True);
    }

    [Test]
    public void MovementSkipsUnresolvedStopsAndToleratesShortFrameTables()
    {
        JsonObject raw = JsonNode.Parse("""
            {"date":"20240229","pos":{"x":13000000,"y":52000000},"stopL":[{"locX":-1},{"locX":2},
              {"locX":0,"aTimeS":"124500"}],"ani":{"mSec":[0,100],"fromLocations":[{"id":"a"}],
              "toLocations":[{"id":"b"}],"polyline":{"type":"FeatureCollection","features":[]}}}
            """)!.AsObject();
        JsonArray locations = new(new JsonObject {["type"] = "S", ["extId"] = "123", ["name"] = "Station", ["lines"] = new JsonArray()});

        Models.Movement item = Movement.Parse(raw, TimeZoneInfo.Utc, locations, true, true, true);

        Assert.That(item.Location?.Longitude, Is.EqualTo(13));
        Assert.That(item.NextStopovers, Has.Length.EqualTo(1));
        Assert.That(item.Frames, Has.Length.EqualTo(2));
        Assert.That(item.Frames![1].Destination, Is.Null);
        Assert.That(Movement.Parse(new() {["pos"] = new JsonObject {["x"] = 1}}).Location, Is.Null);
    }
    [TestCase(-1)]
    [TestCase(2)]
    [TestCase(99)]
    public void MissingLocationReferencesDoNotInvalidateTimeData(int index)
    {
        JsonArray locations = new(null, new JsonObject {["type"] = "station", ["id"] = "abc"});
        JsonObject raw = new()
        {
            ["locX"] = index, ["aTimeS"] = "120000", ["dTimeS"] = "120100",
            ["aProgType"] = "CALCULATED", ["dProgType"] = "PROGNOSED"
        };

        JsonObject parsed = Stopover.ParseJson(raw, "20241001", TimeZoneInfo.Utc, locations);

        Assert.That(parsed["stop"], Is.Null);
        Assert.That(parsed["arrivalPrognosisType"]?.ToString(), Is.EqualTo("calculated"));
        Assert.That(parsed["departurePrognosisType"]?.ToString(), Is.EqualTo("prognosed"));
        raw["locX"] = 0;
        Assert.That(Stopover.Parse(raw, "20241001", TimeZoneInfo.Utc, locations).Stop, Is.Null);
        raw["locX"] = 1;
        Assert.That(Stopover.Parse(raw, "20241001", TimeZoneInfo.Utc, locations).Stop?.Id, Is.EqualTo("abc"));
    }

    [Test]
    public void DuplicateOrPartialServiceCalendarsAreAmbiguous()
    {
        JsonObject trip = JsonNode.Parse("""
            {"jid":"t","stopL":[{"idx":0},{"idx":1}],"sDaysL":[null,{},{"fLocIdx":1,"tLocIdx":1},
             {"fLocIdx":0,"tLocIdx":"invalid"},{"fLocIdx":0,"tLocIdx":0},
             {"fLocIdx":0,"tLocIdx":1,"sDaysB":"80"},{"fLocIdx":0,"tLocIdx":1,"sDaysB":"40"}]}
            """)!.AsObject();

        JsonObject parsed = Trip.ParseJson(trip, TimeZoneInfo.Utc, includeScheduledDays: true, timetableStart: "20240401",
            timetableEnd: "20240408");

        Assert.That(parsed.ContainsKey("scheduledDays"), Is.True);
        Assert.That(parsed["scheduledDays"], Is.Null);
        Assert.That(Trip.ParseJson(trip).ContainsKey("scheduledDays"), Is.False);
    }

    [Test]
    public void SuccessfulResponseCanOmitPayloadOrReturnIsolatedData()
    {
        JsonObject service = new() {["err"] = "OK"};
        JsonObject envelope = new() {["svcResL"] = new JsonArray(service)};

        Assert.That(Request.ParseResponse(envelope), Is.Null);
        service["res"] = new JsonObject {["count"] = 1};
        JsonNode payload = Request.ParseResponseJson(envelope)!;
        payload["count"] = 2;
        Assert.That(service["res"]!["count"]!.GetValue<int>(), Is.EqualTo(1));
        Assert.That(Request.ParseResponse(envelope)?.Payload.GetProperty("count").GetInt32(), Is.EqualTo(1));
    }

    [Test]
    public void UnrecognizedCodeRetainsFallbackMessage()
    {
        HafasException error = HafasException.FromCode("MISSING");

        Assert.That(error.HafasCode, Is.EqualTo("MISSING"));
        Assert.That(error.Message, Does.Contain("unknown error"));
        Assert.That(error.ShouldRetry, Is.False);
    }

    [Test]
    public void CancellationOnArrivalOverridesScheduledPlatform()
    {
        JsonObject raw = JsonNode.Parse("""
            {"aCncl":true,"aTimeS":"101000","aPlatfS":{"txt":"4"},"aPlatfR":{"txt":"5"},
             "dPltfS":"6","dPltfR":"7","dInS":true,"aOutS":false}
            """)!.AsObject();

        JsonObject parsed = Stopover.ParseJson(raw, "20240229", TimeZoneInfo.Utc);

        Assert.That(parsed["arrival"], Is.Null);
        Assert.That(parsed["cancelled"]!.GetValue<bool>(), Is.True);
        Assert.That(parsed["passBy"], Is.Null);
        Assert.That(parsed["plannedArrivalPlatform"]?.ToString(), Is.EqualTo("4"));
    }
}
