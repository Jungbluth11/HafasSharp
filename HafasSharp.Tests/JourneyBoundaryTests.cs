using System.Text.Json.Nodes;
using HafasSharp.P;
using HafasSharp.Parse;
using NUnit.Framework;

namespace HafasSharp.Tests;

public class JourneyBoundaryTests
{
    private const string Date = "20240229";

    private static JsonObject Data(string value)
    {
        return JsonNode.Parse(value)!.AsObject();
    }

    [TestCase("WALK", false)]
    [TestCase("TRSF", true)]
    [TestCase("DEVI", true)]
    [TestCase("CHKI", false)]
    public void FootSectionsPreserveDistanceAndTransferType(string kind, bool transfer)
    {
        JsonObject raw = Data("""
            {"gis":{"dist":450,"remarkRefs":[{"hint":{"text":"stairs"}}]},
             "dep":{"dTimeS":"100000","dTimeR":"100100","dTZOffset":0,"location":{"id":"a"}},
             "arr":{"aTimeS":"101000","aTimeR":"101300","aTZOffset":60,"location":{"id":"b"}}}
            """);
        raw["type"] = kind;

        Models.Leg leg = JourneyLeg.Parse(raw, Date, TimeZoneInfo.Utc, includeRemarks: true);

        Assert.That(leg.Walking, Is.True);
        Assert.That(leg.Transfer ?? false, Is.EqualTo(transfer));
        Assert.That(leg.Distance, Is.EqualTo(450));
        Assert.That(leg.DepartureDelay, Is.EqualTo(60));
        Assert.That(leg.ArrivalDelay, Is.EqualTo(180));
    }

    [Test]
    public void CancelledTrainKeepsPlannedTimesAndExcludesPassThroughStops()
    {
        JsonObject raw = Data("""
            {"type":"JNY","dep":{"locX":0,"dTimeS":"090000","dCncl":true,"dPlatfS":{"txt":"1"}},
             "arr":{"locX":1,"aTimeS":"091000","aTimeR":"091200","aPlatfS":{"txt":"2"},"aPlatfR":{"txt":"3"}},
             "jny":{"jid":"trip","isRchbl":false,"dirTxt":"Centre","pos":{"x":13400000,"y":52500000},
             "stopL":[{"locX":0,"dTimeS":"090000"},{"locX":0,"aTimeS":"090500","dTimeS":"090500","dInS":false,"aOutS":false},
             {"locX":1,"aTimeS":"091000"}],"freq":{"minC":5,"maxC":10,"numC":3,
             "jnyL":[{"jid":"alt","stopL":[{"dTimeS":"093000"}]}]},"poly":{"crdEncYX":"??"},
             "remarkRefs":[{"hint":{"text":"wifi"}}]}}
            """);
        JsonArray locations = JsonNode.Parse("""[{"type":"S","extId":"1","name":"Start"},{"type":"S","extId":"2","name":"End"}]""")!.AsArray();

        Models.Leg leg = JourneyLeg.Parse(raw, Date, TimeZoneInfo.Utc, locations, true, includeRemarks: true);

        Assert.That(leg.TripId, Is.EqualTo("trip"));
        Assert.That(leg.Cancelled, Is.True);
        Assert.That(leg.Departure, Is.Null);
        Assert.That(leg.PlannedDeparture, Is.Not.Null);
        Assert.That(leg.Destination?.Id, Is.EqualTo("2"));
        Assert.That(leg.ArrivalDelay, Is.EqualTo(120));
        Assert.That(leg.Stopovers, Has.Length.EqualTo(2));
    }

    [Test]
    public void JourneyResolvesCalendarAndReconstructionToken()
    {
        JsonObject raw = Data("""
            {"date":"20240229","secL":[{"type":"WALK","dep":{"dTimeS":"080000"},"arr":{"aTimeS":"080500"}}],
             "recon":{"ctx":"saved"},"ctxRecon":"fallback","freq":{"minC":3,"maxC":9,"numC":4},
             "sDays":{"sDaysB":"80"},"remarkRefs":[{"hint":{"text":"test"}}]}
            """);

        JsonObject journey = Journey.ParseJson(raw, TimeZoneInfo.Utc, includeRemarks: true, timetableStart: Date,
            timetableEnd: "20240307", includeScheduledDays: true);

        Assert.That(journey["refreshToken"]?.ToString(), Is.EqualTo("saved"));
        Assert.That(journey["scheduledDays"]?["2024-02-29"]?.GetValue<bool>(), Is.True);
        Assert.That(journey["scheduledDays"]?["2024-03-01"]?.GetValue<bool>(), Is.False);
        Assert.That(Journey.Parse(raw).Legs, Has.Length.EqualTo(1));
    }

    [TestCase("120000", "115900", -60)]
    [TestCase("235900", "1000100", 120)]
    [TestCase("000000", "000000", 0)]
    public void DelayUsesServiceDayAcrossMidnight(string planned, string forecast, int seconds)
    {
        JourneyWhen time = When.Parse(Date, planned, forecast, 60);
        JourneyWhen cancelled = When.Parse(Date, planned, forecast, 60, true);

        Assert.That(time.DelaySeconds, Is.EqualTo(seconds));
        Assert.That(cancelled.When, Is.Null);
        Assert.That(cancelled.PlannedWhen, Is.EqualTo(time.PlannedWhen));
        Assert.That(When.Parse(Date, null, null).DelaySeconds, Is.Null);
    }

    [Test]
    public void BoardEntriesUseTheCorrectArrivalAndDepartureTimes()
    {
        JsonObject raw = Data("""
            {"date":"20240229","jid":"test","dirTxt":"Town","pos":{"x":13400000,"y":52500000},
             "stbStop":{"location":{"id":"a"},"aTimeS":"105900","dTimeS":"110000","dTimeR":"110100",
             "aPlatfS":{"txt":"1"},"dPlatfS":{"txt":"2"},"dPlatfR":{"txt":"3"}},
             "stopL":[{"aTimeS":"105900","dTimeS":"110000","location":{"id":"a"}}]}
            """);

        Models.BoardEntry arrival = Arrival.Parse(raw, TimeZoneInfo.Utc);
        Models.BoardEntry departure = Departure.Parse(raw, TimeZoneInfo.Utc);

        Assert.That(arrival.When, Does.Contain("10:59"));
        Assert.That(departure.When, Does.Contain("11:01"));
        Assert.That(departure.Delay, Is.EqualTo(60));
        Assert.That(departure.Platform, Is.EqualTo("3"));
        Assert.Throws<FormatException>(() => Arrival.Parse(new()));
    }

    [Test]
    public void AnimationFramesFollowProviderTiming()
    {
        JsonObject raw = Data("""
            {"jid":"t","date":"20240229","pos":{"x":13000000,"y":52000000},"dirTxt":"East",
             "stopL":[{"dTimeS":"100000","location":{"id":"a"}},{"aTimeS":"103000","location":{"id":"b"}}],
             "ani":{"mSec":[0,1000],"fromLocations":[{"id":"a"}],"toLocations":[{"id":"b"}],"poly":{"crdEncYX":"??"}}}
            """);

        Models.Movement movement = Movement.Parse(raw, TimeZoneInfo.Utc, polylines: true);

        Assert.That(movement.TripId, Is.EqualTo("t"));
        Assert.That(movement.Frames, Has.Length.EqualTo(2));
        Assert.That(movement.Frames![1].T, Is.EqualTo(1000));
        Assert.That(movement.Frames[1].Origin, Is.Null);
    }

    [TestCase("S", "stop")]
    [TestCase("P", "location")]
    [TestCase("A", "location")]
    public void LocationDecodesCoordinatesAndNormalizesIds(string kind, string expected)
    {
        JsonObject raw = Data("""
            {"extId":"000123","name":"Central","crd":{"x":-1234567,"y":52000000},"pCls":1,
             "lid":"A=1@L=321@X=1@Y=2@","gidL":["test:123","invalid"]}
            """);
        raw["type"] = kind;

        JsonObject parsed = Location.ParseJson(raw, ProviderProfiles.Create("bvg"));

        Assert.That(parsed["type"]?.ToString(), Is.EqualTo(expected));
        Assert.That((parsed["location"] ?? parsed)["longitude"]!.GetValue<double>(), Is.EqualTo(-1.234567));
        Assert.That(Location.Parse(raw).Id, Is.EqualTo("123"));
    }
}
