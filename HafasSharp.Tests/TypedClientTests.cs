using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using HafasSharp.Models;
using HafasSharp.P;
using HafasSharp.P.Db;
using NUnit.Framework;

namespace HafasSharp.Tests;

public class TypedClientTests
{
    private const string Board = """
        {"jnyL":[{"jid":"board-trip","date":"20211028","stbStop":{"locX":0,"aTimeS":"103500","dTimeS":"103600"}}],
         "common":{"locL":[{"type":"S","extId":"900100001","name":"Alexanderplatz"}]}}
        """;
    private const string Connections = """
        {"outConL":[{"date":"20230912","secL":[],"ctxRecon":"refresh-1"}],"outCtxScrF":"later"}
        """;
    private const string Locations = """
        [{"type":"S","extId":"900100001","name":"Alexanderplatz","gidL":["A×de:11000:900100001"]},
         {"type":"S","extId":"900100002","name":"Museum"}]
        """;
    private const string Origin = "900100001";
    private const string Target = "900100002";
    private const string Vehicle = """
        {"jid":"trip-1","date":"20211028","stopL":[{"locX":0,"dTimeS":"103500"},{"locX":1,"aTimeS":"104000"}]}
        """;

    private static readonly DateTimeOffset When = new(2023, 9, 12, 12, 0, 0, TimeSpan.Zero);

    private static JsonObject Station => new() {["type"] = "station", ["id"] = Origin};

    [TestCase(false)]
    [TestCase(true)]
    public async Task ArrivalsReturnTripId(bool useObject)
    {
        using HafasClient client = Create(Board);

        ArrivalsResult? result = useObject
            ? await client.ArrivalsAsync(Station, When)
            : await client.ArrivalsAsync(Origin, When);

        Assert.That(result?.Arrivals?[0].TripId, Is.EqualTo("board-trip"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task DeparturesReturnTripId(bool useObject)
    {
        using HafasClient client = Create(Board);

        DeparturesResult? result = useObject
            ? await client.DeparturesAsync(Station, When)
            : await client.DeparturesAsync(Origin, When);

        Assert.That(result?.Departures?[0].TripId, Is.EqualTo("board-trip"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task JourneysReturnPagingReference(bool useObject)
    {
        using HafasClient client = Create(Connections);
        JsonObject destination = new() {["type"] = "station", ["id"] = Target};

        JourneysResult? result = useObject
            ? await client.JourneysAsync(Station, destination, When)
            : await client.JourneysAsync(Origin, Target, When);

        Assert.That(result?.LaterRef, Is.EqualTo("later"));
        Assert.That(result?.Journeys, Has.Length.EqualTo(1));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task JourneysFromTripReturnDbFare(bool useObject)
    {
        using HafasClient client = Recorded("db-fare-details", "db");
        JsonObject previous = new() {["stop"] = Station, ["departure"] = When.ToString("O")};
        JsonObject destination = new() {["type"] = "station", ["id"] = Target};
        JourneyOptions options = new() {Tickets = true};

        JourneysResult? result = useObject
            ? await client.JourneysFromTripAsync("trip-1", previous, destination, dbOptions: options)
            : await client.JourneysFromTripAsync("trip-1", Origin, When, Target, dbOptions: options);

        Assert.That(result?.Journeys?[0].Price?.Amount, Is.EqualTo(19.99m));
    }

    [Test]
    public async Task LinesReturnProviderId()
    {
        using HafasClient client = Create("""{"lineL":[{"lineId":"u5","line":{"name":"U5"}}]}""");

        LinesResult? result = await client.LinesAsync("U5");

        Assert.That(result?.Lines?[0].Id, Is.EqualTo("u5"));
    }

    [TestCase("[]", 0)]
    [TestCase(Locations, 2)]
    public async Task LocationsReturnStationArray(string locations, int count)
    {
        using HafasClient client = Create($$"""{"match":{"locL":{{locations}} } }""");

        Stop[]? matches = await client.LocationsAsync("Berlin");

        Assert.That(matches, Has.Length.EqualTo(count));

        if (count > 0)
        {
            Assert.That(matches![0].StationDhid, Is.EqualTo("de:11000:900100001"));
            Assert.That(matches[1].Name, Is.EqualTo("Museum"));
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task NearbyReturnsMatchingStops(bool useObject)
    {
        using HafasClient client = Create($$"""{"locL":{{Locations}}}""");
        JsonObject location = new() {["type"] = "location", ["latitude"] = 52.5, ["longitude"] = 13.4};

        Stop[]? stops = useObject ? await client.NearbyAsync(location) : await client.NearbyAsync(52.5, 13.4);

        Assert.That(stops, Has.Length.EqualTo(2));
        Assert.That(stops![0].StationDhid, Is.EqualTo("de:11000:900100001"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task RadarReturnsBvgOccupancyAndRemainingRemarks(bool useObject)
    {
        using HafasClient client = Recorded("bvg-radar", "bvg");
        JsonObject box = new() {["north"] = 52.6, ["west"] = 13.3, ["south"] = 52.4, ["east"] = 13.5};

        RadarResult? result = useObject
            ? await client.RadarAsync(box, When, remarks: true)
            : await client.RadarAsync(52.6, 13.3, 52.4, 13.5, When, remarks: true);

        Stopover stopover = result!.Value.Movements![0].NextStopovers![0];
        Assert.That(stopover.Occupancy, Is.EqualTo("medium"));
        Assert.That(stopover.Remarks![0].Code, Is.EqualTo("wifi"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task ReachableFromGroupsStationsByDuration(bool useObject)
    {
        using HafasClient client = Create($$"""
            {"common":{"locL":{{Locations}} },"posL":[{"dur":12,"locX":1},{"dur":5,"locX":0}]}
            """);

        ReachableResult? result = useObject
            ? await client.ReachableFromAsync(Station, When)
            : await client.ReachableFromAsync(Origin, When);

        Assert.That(result?.Reachable?[0].Duration, Is.EqualTo(5));
        Assert.That(result?.Reachable?[1].Stations?[0].Name, Is.EqualTo("Museum"));
    }

    [Test]
    public async Task RefreshJourneyReturnsDbTicketDetails()
    {
        using HafasClient client = Recorded("db-fare-details", "db");
        JourneyOptions options = new() {Tickets = true, GenerateUnreliableTicketUrls = true};

        JourneyResult? result = await client.RefreshJourneyAsync("test-token", dbOptions: options);

        Journey journey = result!.Value.Journey!.Value;
        Assert.That(journey.Price?.Amount, Is.EqualTo(19.99m));
        Ticket ticket = journey.Tickets![0];
        Assert.That(ticket.PriceObj?.Amount, Is.EqualTo(1999));
        Assert.That(ticket.PriceObj?.Hint, Is.EqualTo("Sparpreis"));
        Assert.That(ticket.Url, Does.Contain("shpCtx="));
    }

    [Test]
    public async Task RemarksReturnWarningText()
    {
        using HafasClient client = Create("""{"msgL":[{"hid":"notice","head":"Closure","text":"Use platform 2"}]}""");

        RemarksResult? result = await client.RemarksAsync(When);

        Assert.That(result?.Remarks?[0].Id, Is.EqualTo("notice"));
    }

    [Test]
    public async Task SendPreservesCustomServicePayload()
    {
        using HafasClient client = Create("""{"custom":{"number":17}}""");

        ServiceResponse? result = await client.SendAsync("ServerInfo", new());

        Assert.That(result?.Payload.GetProperty("custom").GetProperty("number").GetInt32(), Is.EqualTo(17));
    }

    [Test]
    public async Task ServerInfoReturnsVersion()
    {
        using HafasClient client = Create("""{"hciVersion":"1.42","fpB":"20230912"}""");

        ServerInfo? result = await client.ServerInfoAsync();

        Assert.That(result?.HciVersion, Is.EqualTo("1.42"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task StopReturnsStationIdentifier(bool useObject)
    {
        using HafasClient client = Create($$"""{"locL":{{Locations}}}""");

        Stop? stop = useObject ? await client.StopAsync(Station) : await client.StopAsync(Origin);

        Assert.That(stop?.StationDhid, Is.EqualTo("de:11000:900100001"));
    }

    [Test]
    public async Task TripReturnsRequestedId()
    {
        using HafasClient client = Create($$"""{"common":{"locL":{{Locations}} },"journey":{{Vehicle}}}""");

        TripResult? result = await client.TripAsync("trip-1");

        Assert.That(result?.Trip?.Id, Is.EqualTo("trip-1"));
    }

    [Test]
    public async Task TripsByNameReturnsMatchingTrip()
    {
        using HafasClient client = Create($$"""{"common":{"locL":{{Locations}} },"jnyL":[{{Vehicle}}]}""");

        TripsResult? result = await client.TripsByNameAsync("U5");

        Assert.That(result?.Trips?[0].Id, Is.EqualTo("trip-1"));
    }

    [Test]
    public async Task StopReturnsDbFacilitiesAndOpeningHours()
    {
        JsonArray fixtures = ProviderProfileTests.ReadFixture("parser-cases.json");
        JsonNode common = fixtures.Single(row => row!["name"]!.GetValue<string>() == "db-opening-hours-and-facilities")!["common"]!;
        JsonObject payload = new() {["common"] = common.DeepClone(), ["locL"] = common["locL"]!.DeepClone()};
        using HafasClient client = Create(payload.ToJsonString(), "db");

        Stop? station = await client.StopAsync("8011160");

        Assert.That(station?.Facilities?.Toilets?.Available, Is.False);
        Assert.That(station?.ReisezentrumOpeningHours?.Montag, Is.EqualTo("08:00–18:00"));
    }

    [Test]
    public async Task TripExtractsBvgOccupancy()
    {
        using HafasClient client = Create($$"""
            {"common":{"locL":{{Locations}},"remL":[{"type":"A","code":"text.occup.jny.max.13","txtN":"High"}]},
             "journey":{"jid":"trip-1","date":"20211028","msgL":[{"type":"REM","remX":0}],
                        "stopL":[{"locX":0,"dTimeS":"103500"},{"locX":1,"aTimeS":"104000"}]} }
            """);

        TripResult? result = await client.TripAsync("trip-1", remarks: true);

        Assert.That(result?.Trip?.Occupancy, Is.EqualTo("high"));
    }

    [Test]
    public async Task StationHierarchyIgnoresInvalidIndexesAndBreaksCycles()
    {
        using HafasClient client = Create("""
            {"locL":[{"type":"S","extId":"900100001","name":"Centre","stopLocL":[1,99,-1,"bad"],"entryLocL":[2,99],
              "globalIdL":[{"type":"A","id":"de:test"}],"meta":true,"lines":[{"name":"U5"}]}],
             "common":{"locL":[{"type":"S","name":"Centre","extId":"900100001","stopLocL":[1]},
              {"type":"S","name":"Platform","extId":"900100002","mMastLocX":0,"stopLocL":[0,1]},
              {"type":"S","name":"East","crd":{"x":13400000,"y":52000000}}]}}
            """);

        Stop? stop = await client.StopAsync(Origin, linesOfStops: true);

        Assert.That(stop?.Stops, Has.Length.EqualTo(1));
        Assert.That(stop?.Stops?[0].Name, Is.EqualTo("Platform"));
        Assert.That(stop?.Entrances, Has.Length.EqualTo(1));
        Assert.That(stop?.Ids?["ifopt"], Is.EqualTo("de:test"));
        Assert.That(stop?.Lines?[0].Name, Is.EqualTo("U5"));
    }

    [TestCase("oebb")]
    [TestCase("nahsh")]
    [TestCase("pkp")]
    public async Task NearbyRespectsResultLimitAndDistance(string provider)
    {
        using HafasClient client = Create("""
            {"locL":[{"type":"S","extId":"000123","name":"-Museum-","dist":42,"crd":{"x":13400000,"y":52000000}},
                     {"type":"S","extId":"456","name":"Other","dist":80}]}
            """, provider);

        Stop[]? matches = await client.NearbyAsync(52, 13, results: 1, linesOfStops: true);

        Assert.That(matches, Has.Length.EqualTo(1));
        Assert.That(matches![0].Distance, Is.EqualTo(42));
        Assert.That(await client.NearbyAsync(52, 13, results: 0), Is.Empty);
    }

    [Test]
    public async Task LineSearchResolvesDirectionsAndDetailedTrips()
    {
        using HafasClient client = Create($$"""
            {"common":{"dirL":[{"txt":"Town"}],"locL":{{Locations}} },
             "lineL":[{"lineId":"u5","line":{"name":"U5"},"dirRefL":[-1,0,9],"jnyL":[{{Vehicle}}]}]}
            """);

        JsonNode? result = await client.LinesJsonAsync("U5");

        Assert.That(result!["lines"]![0]!["directions"]![0]!.ToString(), Is.EqualTo("Town"));
        Assert.That(result["lines"]![0]!["trips"]![0]!["id"]!.ToString(), Is.EqualTo("trip-1"));
    }

    [Test]
    public async Task StationBoardUsesProductEndpointsAndResolvesLists()
    {
        using HafasClient client = Create($$"""
            {"common":{"locL":{{Locations}},"prodL":[{"name":"U5","cls":2}]},
             "jnyL":[{"jid":"x","date":"20211028","prodX":0,"prodL":[{"fLocX":0,"tLocX":1}],
             "stbStop":{"locX":0,"dTimeS":"100000"},"stopL":[{"locX":0,"dTimeS":"100000","fLocX":[0,-1],"tLocX":[1,5]}]}]}
            """);

        JsonNode? board = await client.DeparturesJsonAsync(Origin, When, stopovers: true, directionId: Target, lineId: "U5");

        Assert.That(board!["departures"]![0]!["destination"]!["name"]!.ToString(), Is.EqualTo("Museum"));
        Assert.That(board["departures"]![0]!["nextStopovers"]!.AsArray(), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task JourneysFromTripCutsOffStopsBeforeBoarding()
    {
        using HafasClient client = Create("""
            {"common":{"locL":[{"type":"S","extId":"8000001","name":"Before"},{"type":"S","extId":"8000002","name":"Start"},
            {"type":"S","extId":"8000003","name":"End"}]},"outConL":[{"date":"20230912","secL":[
             {"type":"JNY","dep":{"locX":0,"dTimeS":"090000"},"arr":{"locX":2,"aTimeS":"093000"},
              "jny":{"jid":"t","stopL":[{"locX":0,"dTimeS":"090000"},{"locX":1,"dTimeS":"091000"},
              {"locX":2,"aTimeS":"093000"}]}}]}]}
            """, "db");

        JourneysResult? result = await client.JourneysFromTripAsync("t", "8000002", When, "8000003", stopovers: true,
            tickets: true);

        Leg leg = result!.Value.Journeys![0].Legs![0];
        Assert.That(leg.Origin?.Id, Is.EqualTo("8000002"));
        Assert.That(leg.Destination?.Id, Is.EqualTo("8000003"));
        Assert.That(leg.Stopovers, Has.Length.EqualTo(2));
    }

    [TestCase("db")]
    [TestCase("vbb")]
    [TestCase("nahsh")]
    public async Task JourneySearchPreservesProviderFareAndHandlesVia(string provider)
    {
        using HafasClient client = Create("""
            {"outConL":[{"date":"20230912","secL":[],"trfRes":{"fareSetL":[{"name":"Local","desc":"ABC",
              "fareL":[{"name":"Adult","prc":310,"cur":"EUR","price":{"amount":310}}]}]}}]}
            """, provider);

        JourneysResult? result = await client.JourneysAsync(Origin, Target, When, tickets: true, viaStationId: "900100003",
            walkingSpeed: "fast", bike: true, accessibility: "partial", stopovers: true, polylines: true);

        Assert.That(result?.Journeys, Has.Length.EqualTo(1));
        Assert.That(result?.Journeys?[0].Tickets, Has.Length.EqualTo(1));
    }

    [Test]
    public async Task EmptyCollectionsRemainUsable()
    {
        using HafasClient client = Create("{}");

        Assert.That((await client.JourneysAsync(Origin, Target))?.Journeys, Is.Empty);
        Assert.That((await client.RadarAsync(53, 13, 52, 14))?.Movements, Is.Empty);
        Assert.That((await client.LinesAsync("U5"))?.Lines, Is.Empty);
    }

    [Test]
    public async Task ServerTimeUsesProfileTimezoneAndIgnoresInvalidTimestamps()
    {
        using HafasClient client = Create("""{"sD":"20240229","sT":"120000","planrtTS":"invalid"}""");

        ServerInfo? info = await client.ServerInfoAsync();

        Assert.That(info?.ServerTime, Is.EqualTo("2024-02-29T12:00:00+01:00"));
        Assert.That(info?.RealtimeDataUpdatedAt, Is.Null);
    }

    [Test]
    public async Task ServerTimestampAndCustomRequestTransforms()
    {
        using HafasClient client = Create("""{"sD":"20240229","sT":"120000","planrtTS":"invalid"}""");
        HafasRequestOptions options = new()
        {
            Language = "en",
            RoutingMode = "REALTIME",
            TransformRequestBody = SetTestFlag,
            TransformRequest = AddHeader
        };

        ServerInfo? info = await client.ServerInfoAsync(requestOptions: options);

        Assert.That(info?.ServerTime, Is.EqualTo("2024-02-29T12:00:00+01:00"));
        Assert.That(info?.RealtimeDataUpdatedAt, Is.Null);
    }

    [Test]
    public async Task PreviousTripCanStartAtAnIntermediateStop()
    {
        using HafasClient client = Create("""
            {"common":{"locL":[{"type":"S","extId":"8000001","name":"Before"},{"type":"S","extId":"8000002","name":"Start"},
            {"type":"S","extId":"8000003","name":"End"}]},"outConL":[{"date":"20230912","secL":[
             {"type":"JNY","dep":{"locX":0,"dTimeS":"090000"},"arr":{"locX":2,"aTimeS":"093000"},
              "jny":{"jid":"t","stopL":[{"locX":0,"dTimeS":"090000"},{"locX":1,"dTimeS":"091000"},
              {"locX":2,"aTimeS":"093000"}]}}]}]}
            """, "db");

        JourneysResult? result = await client.JourneysFromTripAsync("t", "8000002", When, "8000003", stopovers: true,
            tickets: true);

        Leg leg = result!.Value.Journeys![0].Legs![0];
        Assert.That(leg.Origin?.Id, Is.EqualTo("8000002"));
        Assert.That(leg.Destination?.Id, Is.EqualTo("8000003"));
        Assert.That(leg.Stopovers, Has.Length.EqualTo(2));
    }

    [TestCase("db")]
    [TestCase("vbb")]
    [TestCase("nahsh")]
    public async Task FaresSurviveSearchWithIntermediateStation(string provider)
    {
        using HafasClient client = Create("""
            {"outConL":[{"date":"20230912","secL":[],"trfRes":{"fareSetL":[{"name":"Local","desc":"ABC",
              "fareL":[{"name":"Adult","prc":310,"cur":"EUR","price":{"amount":310}}]}]}}]}
            """, provider);

        JourneysResult? result = await client.JourneysAsync(Origin, Target, When, tickets: true, viaStationId: "900100003",
            walkingSpeed: "fast", bike: true, accessibility: "partial", stopovers: true, polylines: true);

        Assert.That(result?.Journeys, Has.Length.EqualTo(1));
        Assert.That(result?.Journeys?[0].Tickets, Has.Length.EqualTo(1));
    }

    [Test]
    public async Task MissingListsProduceEmptyArrays()
    {
        using HafasClient client = Create("{}");

        Assert.That((await client.JourneysAsync(Origin, Target))?.Journeys, Is.Empty);
        Assert.That((await client.RadarAsync(53, 13, 52, 14))?.Movements, Is.Empty);
        Assert.That((await client.LinesAsync("U5"))?.Lines, Is.Empty);
    }

    private static void AddHeader(HafasRequestContext context, HttpRequestMessage request)
    {
        request.Headers.Add("X-Offline", "1");
    }

    private static JsonObject SetTestFlag(HafasRequestContext context, JsonObject body)
    {
        body["test"] = true;

        return body;
    }

    private static HafasClient Create(string payload, string provider = "bvg")
    {
        return new(ProviderProfiles.Create(provider), "HafasSharp offline tests", new HttpClient(new Handler(payload)));
    }

    private static HafasClient Recorded(string fixture, string provider)
    {
        JsonNode row = ProviderProfileTests.ReadFixture("provider-responses.json")
            .Single(item => item!["name"]!.GetValue<string>() == fixture)!;

        return Create(row["response"]!["svcResL"]![0]!["res"]!.ToJsonString(), provider);
    }

    private sealed class Handler(string payload) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            JsonObject service = new() {["err"] = "OK", ["res"] = JsonNode.Parse(payload)};
            JsonObject envelope = new() {["err"] = "OK", ["svcResL"] = new JsonArray(service)};

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(envelope.ToJsonString(), Encoding.UTF8, "application/json")
            });
        }
    }
}
