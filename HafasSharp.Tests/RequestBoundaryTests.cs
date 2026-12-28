using System.Text.Json.Nodes;
using HafasSharp.Format;
using HafasSharp.Models;
using HafasSharp.P;
using NUnit.Framework;

namespace HafasSharp.Tests;

public class RequestBoundaryTests
{
    private static readonly DateTimeOffset When = new(2024, 2, 29, 23, 59, 59, TimeSpan.Zero);

    [TestCase(-90, -180)]
    [TestCase(90, 180)]
    [TestCase(0, 0)]
    public void GeographicBoundariesAreValid(double latitude, double longitude)
    {
        JsonObject address = new() {["address"] = "Example 1", ["latitude"] = latitude, ["longitude"] = longitude};
        JsonObject poi = new() {["poi"] = true, ["id"] = "42", ["name"] = "Museum", ["latitude"] = latitude,
            ["longitude"] = longitude};

        Assert.That(Location.Format(address).Type, Is.EqualTo("A"));
        Assert.That(Location.Format(poi).Name, Is.EqualTo("Museum"));
        Assert.That(Address.Format("Example 1", latitude, longitude).Lid, Does.Contain("X="));
        Assert.That(Poi.Format("42", "Museum", latitude, longitude).Lid, Does.Contain("Y="));
        Assert.That(NearbyReq.Format(latitude, longitude, 0).Meth, Is.EqualTo("LocGeoPos"));
    }

    [TestCase(90.0001, 0)]
    [TestCase(-91, 0)]
    [TestCase(0, 181)]
    [TestCase(0, -180.001)]
    [TestCase(double.NaN, 0)]
    [TestCase(0, double.PositiveInfinity)]
    public void InvalidCoordinatesAreRejected(double latitude, double longitude)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Address.Format("Street", latitude, longitude));
    }

    [TestCase("{}")]
    [TestCase("""{"type":"station","id":" "}""")]
    [TestCase("""{"type":"stop"}""")]
    [TestCase("""{"latitude":0,"longitude":0}""")]
    [TestCase("""{"latitude":"bad","longitude":0,"address":"A"}""")]
    [TestCase("""{"latitude":1,"longitude":2,"poi":true,"id":"x"}""")]
    public void IncompleteLocationIsRejected(string json)
    {
        JsonObject raw = JsonNode.Parse(json)!.AsObject();

        Assert.Throws<ArgumentException>(() => Location.Format(raw));
    }

    [Test]
    public void StationAndStopRequestsUseLocationIdentifiers()
    {
        JsonObject stop = new() {["type"] = "stop", ["id"] = "123"};

        Assert.That(Location.Format(stop).Lid, Is.EqualTo(Location.Format("123").Lid));
        Assert.That(RequestFormatting.FormatLocation("123").Lid, Does.Contain("L=123@"));
        Assert.That(StopReq.Format("123").Meth, Is.EqualTo("LocDetails"));
        Assert.That(LinesReq.Format("U1").Meth, Is.EqualTo("LineMatch"));
        Assert.That(LocationsReq.Format("A", 1, false).Meth, Is.EqualTo("LocMatch"));
        Assert.That(LocationFilter.Format(true, false, false), Is.Not.EqualTo(LocationFilter.Format(false, true, true)));
    }

    [Test]
    public void JourneySearchHandlesArrivalPaginationAndTransferOptions()
    {
        ServiceRequest search = RequestFormatting.FormatTripSearchRequest("1", "2", When, arriveBy: true,
            transfers: 2, transferTimeMinutes: 5, results: 3, contextToken: "page", stopovers: true, polylines: true,
            walkingSpeed: "fast", viaStationId: "3", tickets: true);

        Assert.That(search.Meth, Is.EqualTo("TripSearch"));
        Assert.That(search.Req?.OutFrwd, Is.False);
        Assert.That(search.Req?.NumF, Is.EqualTo(3));
        Assert.That(TripReq.Search("1", "2", When).Meth, Is.EqualTo("TripSearch"));
        Assert.That(TripReq.Format("trip", true).Meth, Is.EqualTo("JourneyDetails"));
        Assert.That(RefreshJourneyReq.Format("token", true, true, true).Meth, Is.EqualTo("Reconstruction"));
        Assert.That(RequestFormatting.FormatJourneysFromTripRequest("trip", "1", When, "2", 4, true, true, true).Meth,
            Is.EqualTo("SearchOnTrip"));
    }

    [Test]
    public void TimeBoundRequestsUseSuppliedUtcDateAndTime()
    {
        ServiceRequest board = RequestFormatting.FormatStationBoardRequest("1", "DEP", When, results: 1,
            timeZone: TimeZoneInfo.Utc, lineId: "U1", directionId: "2", supportsPasslist: true, supportsEquivalentStops: true);

        Assert.That(board.Req?.Date, Is.EqualTo("20240229"));
        Assert.That(board.Req?.Time, Is.EqualTo("235959"));
        Assert.That(StationBoardReq.Format("1", "ARR", When).Meth, Is.EqualTo("StationBoard"));
        Assert.That(RemarksReq.Format(When, When.AddHours(1), 1).Meth, Is.EqualTo("HimSearch"));
        Assert.That(ReachableFromReq.Format("1", When).Meth, Is.EqualTo("LocGeoReach"));
        Assert.That(RadarReq.Format(53, 13, 52, 14, When).Meth, Is.EqualTo("JourneyGeoPos"));
        Assert.That(Rectangle.Format(53, 13, 52, 14).LlCrd?.X, Is.EqualTo(13000000));
    }

    [Test]
    public void JourneyMatchCombinesLineOperatorAndStationFilters()
    {
        ServiceRequest request = RequestFormatting.FormatJourneyMatchRequest("U5", false, when: When,
            fromWhen: When.AddMinutes(-5), untilWhen: When.AddMinutes(5), currentlyStoppingAt: "1",
            lineName: "U5", operatorNames: ["BVG"], additionalFilters: new JsonArray(new JsonObject {["type"] = "TEST"}));

        Assert.That(request.Meth, Is.EqualTo("JourneyMatch"));
        Assert.That(request.Req?.JnyFltrL, Has.Length.EqualTo(4));
    }

    [Test]
    public void ProductFiltersRejectEmptyAndUnknownSelections()
    {
        HafasProfile profile = ProviderProfiles.Create("bvg");
        Dictionary<string, bool> disabled = profile.Products.ToDictionary(product => product.Id, _ => false);
        Dictionary<string, bool> unknown = new() {["missing"] = true};

        Assert.Throws<ArgumentException>(() => ProductsFilter.Format(profile, disabled));
        Assert.Throws<ArgumentException>(() => ProductsFilter.Format(profile, unknown));
        Assert.That(ProductsFilter.Format(profile).Type, Is.EqualTo("PROD"));
        Assert.That(Filters.Accessibility("unknown"), Is.Null);
        Assert.That(Filters.Accessibility("complete")?.Type, Is.EqualTo("META"));
    }
}
