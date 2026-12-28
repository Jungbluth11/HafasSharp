using System.Text.Json.Nodes;
using HafasSharp.P;
using HafasSharp.P.Db;
using NUnit.Framework;

namespace HafasSharp.Tests;

public class ProviderBoundaryTests
{
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(9)]
    [TestCase(10)]
    [TestCase(11)]
    [TestCase(12)]
    [TestCase(13)]
    [TestCase(14)]
    [TestCase(15)]
    public void CardCodesRoundTripIncludingClassAndRailplus(int code)
    {
        LoyaltyCard card = LoyaltyCards.Parse(code);

        Assert.That(LoyaltyCards.Format(card.Type, card.Discount, card.TravelClass, card.Railplus ?? false), Is.EqualTo(code));
    }

    [Test]
    public void UnknownCardsUseNoDiscount()
    {
        Assert.That(LoyaltyCards.Format("missing"), Is.Zero);
        Assert.That(LoyaltyCards.Parse(-1).Type, Is.EqualTo(LoyaltyCards.Parse(0).Type));
    }

    [Test]
    public void AgeThresholdsAndInvalidPassengerCombinations()
    {
        Assert.That(Agegroup.FromAge(5), Is.Not.EqualTo(Agegroup.FromAge(6)));
        Assert.That(Agegroup.FromAge(14), Is.Not.EqualTo(Agegroup.FromAge(15)));
        Assert.That(Agegroup.FromAge(26), Is.Not.EqualTo(Agegroup.FromAge(27)));
        Assert.That(Agegroup.FromAge(64), Is.Not.EqualTo(Agegroup.FromAge(65)));
        Assert.Throws<ArgumentOutOfRangeException>(() => Agegroup.FromAge(-1));
        Assert.Throws<ArgumentException>(() => JourneyRequestFormatting.Apply(new(), new()));
        Assert.Throws<ArgumentException>(() => JourneyRequestFormatting.Apply(new(), new() {Age = 18, AgeGroup = "adult"}));
        Assert.Throws<ArgumentOutOfRangeException>(() => JourneyRequestFormatting.Apply(new(), new() {Age = -1}));
    }

    [Test]
    public void BicycleFilterIsIdempotentWhenRefreshingATicket()
    {
        JsonObject service = new() {["req"] = new JsonObject()};
        JourneyOptions options = new() {Age = 15, Tickets = true, FirstClass = true, Bike = true, LoyaltyCardId = 1};

        JourneyRequestFormatting.Apply(service, options, true);
        JourneyRequestFormatting.Apply(service, options, true);

        JsonNode fare = service["req"]!["trfReq"]!;
        Assert.That(fare["jnyCl"]!.GetValue<int>(), Is.EqualTo(1));
        Assert.That(fare["tvlrProf"]![0]!["age"]!.GetValue<int>(), Is.EqualTo(15));
        Assert.That(service["req"]!["jnyFltrL"]!.AsArray(), Has.Count.EqualTo(1));
    }

    [TestCase(1, "low-to-medium")]
    [TestCase(2, "high")]
    [TestCase(3, "very-high")]
    [TestCase(4, "exceptionally-high")]
    [TestCase(5, null)]
    public void LoadFactorsRespectClassAndIgnoreUnknownReferences(int rating, string? expected)
    {
        JsonArray factors = new(new JsonObject {["c"] = "FIRST", ["r"] = rating});
        JsonArray indices = new(-1, 42, 0);

        Assert.That(JourneyParsing.ParseLoadFactor(factors, indices, true), Is.EqualTo(expected));
        Assert.That(JourneyParsing.ParseLoadFactor(factors, indices), Is.Null);
        Assert.That(JourneyParsing.ParseLoadFactor(null, null), Is.Null);
    }

    [TestCase("signal failure", "signal-failure")]
    [TestCase("journey cancelled", "journey-cancelled")]
    [TestCase("additional stop", "additional-stopover")]
    public void DbStatusTextHasStableCode(string text, string expected)
    {
        JsonObject raw = new() {["txtN"] = text};
        JsonObject parsed = new() {["type"] = "status"};

        Assert.That(HintParsing.Parse(raw, parsed)?.Code, Is.EqualTo(expected));
        Assert.That(HintParsing.Parse(new() {["type"] = "A", ["code"] = "fb"})?.Code, Is.EqualTo("bicycle-conveyance"));
        Assert.That(HintParsing.Parse(new() {["type"] = "K", ["txtN"] = "test"})?.Text, Is.EqualTo("test"));
        Assert.That(HintParsing.Parse(new()), Is.Null);
    }

    [Test]
    public void RegionalFaresPreserveUnpricedVariants()
    {
        JsonObject raw = JsonNode.Parse("""
            {"trfRes":{"fareSetL":[{},{"name":"Local","desc":"Zone A","fareL":[
              {"name":"Adult","prc":245,"cur":"EUR","price":{"amount":245}},{"name":"Child","prc":0}]}]}}
            """)!.AsObject();
        JsonObject regional = new();
        JsonObject berlin = new();

        P.Nahsh.JourneyParsing.AddTickets(regional, raw);
        P.Vbb.JourneyParsing.AddTickets(berlin, raw);

        Assert.That(regional["tickets"]![0]!["amount"]!.GetValue<decimal>(), Is.EqualTo(2.45m));
        Assert.That(regional["tickets"]![1]!["hint"], Is.Not.Null);
        Assert.That(berlin["tickets"]![0]!["tickets"]!.AsArray(), Has.Count.EqualTo(2));
        Assert.That(berlin["tickets"]![0]!["tickets"]![0]!["price"]!["amount"]!.ToString(), Is.EqualTo("245"));
    }

    [TestCase("nahsh", 2)]
    [TestCase("saarfahrplan", 1)]
    [TestCase("oebb", 1)]
    [TestCase("unknown", 3)]
    public void MovementFiltersDependOnProvider(string provider, int expected)
    {
        JsonObject movement = JsonNode.Parse("""
            {"nextStopovers":[{},{"arrival":"10:00"},{"stop":{"type":"stop","id":"a","station":{"id":"b","type":"station"}}}],
             "frames":[{"origin":{"type":"location"}},{"origin":{"type":"stop"},"destination":{"type":"station"}}]}
            """)!.AsObject();

        MovementParsing.Apply(provider, movement);

        Assert.That(movement["nextStopovers"]!.AsArray(), Has.Count.EqualTo(expected));
    }
    [TestCase("invalid!", false)]
    [TestCase("bm90LWpzb24=", false)]
    [TestCase("bnVsbA==", false)]
    [TestCase("W10=", false)]
    [TestCase("e30=", false)]
    [TestCase("eyJVcHNlbGwiOiJTMSJ9", true)]
    public void DbFaresHandleCorruptOrIncompleteOfferContexts(string data, bool firstClass)
    {
        JsonObject raw = JsonNode.Parse("""
            {"trfRes":{"fareSetL":[{},{"fareL":[]},{"fareL":[null]},
              {"fareL":[{"name":"Local","ticketL":[{"price":{"amount":1200}}]}]}]}}
            """)!.AsObject();
        raw["trfRes"]!["fareSetL"]![3]!["addData"] = data;
        JsonObject journey = new();
        JourneyOptions options = new() {GenerateUnreliableTicketUrls = true};

        JourneyParsing.AddFareDetails(journey, raw);
        JourneyParsing.AddOfferSelectionUrls(journey, options, "en");

        JsonNode ticket = journey["tickets"]![0]!;
        Assert.That(ticket["firstClass"]!.GetValue<bool>(), Is.EqualTo(firstClass));
        Assert.That(ticket["url"], Is.Null);
        Assert.That(journey["price"]!["amount"]!.GetValue<decimal>(), Is.EqualTo(12m));
    }

    [Test]
    public void TicketUrlEncodesContextAndPassengerSettings()
    {
        string encoded = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("""{"shpCtx":"a+b"}"""));
        JsonObject journey = JsonNode.Parse("""
            {"legs":[{"origin":{"id":"a"},"destination":{"id":"b"},"departure":"20240920"}],
            "refreshToken":"token","tickets":[{},{}]}
            """)!.AsObject();
        journey["tickets"]![0]!["addDataTicketInfo"] = encoded;
        JourneyOptions options = new() {GenerateUnreliableTicketUrls = true, FirstClass = true, Age = 42, LoyaltyCardId = 3};

        JourneyParsing.AddOfferSelectionUrls(journey, options, "de");

        string url = journey["tickets"]![0]!["url"]!.ToString();
        Assert.That(url, Does.Contain("shpCtx=a%2Bb"));
        Assert.That(url, Does.Contain("A.1=42"));
        Assert.That(url, Does.Contain("SS=a"));
        Assert.That(url, Does.Contain("ZS=b"));
        Assert.That(journey["tickets"]![1]!["url"], Is.Null);
    }

    [Test]
    public void DbStationGridsKeepPartialRowsAndDuplicateFacilities()
    {
        JsonObject raw = JsonNode.Parse("""
            {"gridL":[{"title":"Ausstattung","nCols":2,"itemL":[
             {"text":"WC"},{"text":"Ja"},{"text":"WC"},{"text":"Ja"},
             {"text":"Taxi am Bahnhof"},{"text":"Nein"},{"text":"Schliessfächer"},{"text":"Mo-Fr"},
             {"text":"unbekannt"},null,{"text":"incomplete"}]},
             {"title":"Öffnungszeiten Reisezentrum","nCols":2,"itemL":[{"text":""},{"text":"unknown"},{"text":"incomplete"}]},
             {"title":"Details","nCols":2,"itemL":[{"hints":[{"text":"First"}]},
             {"remarkRefs":[{"hint":{"txtN":"Second"}}]},{"text":"Last"}]}]}
            """)!.AsObject();
        JsonObject stop = new() {["type"] = "station"};

        LocationParsing.AddDetails(stop, raw);

        Assert.That(stop["facilities"]!["toilets"]!.GetValue<bool>(), Is.True);
        Assert.That(stop["facilities"]!["lockers"]!.ToString(), Is.EqualTo("mo-fr"));
        Assert.That(stop["grids"]![0]!["rows"]![1]!.AsArray(), Has.Count.EqualTo(1));
        Assert.That(stop["grids"]![0]!["rows"]![0]![1]!.ToString(), Is.EqualTo("Second"));
    }

    [Test]
    public void OccupancySkipsMalformedIndicesAndWrongClass()
    {
        JsonArray factors = JsonNode.Parse("""[null,{},{"c":"SECOND","r":"?"},{"c":"FIRST","r":2},{"c":"SECOND","r":3}]""")!.AsArray();
        JsonArray indexes = JsonNode.Parse("""[null,"?",-1,10,0,1,2,3,4]""")!.AsArray();

        Assert.That(JourneyParsing.ParseLoadFactor(factors, null), Is.Null);
        Assert.That(JourneyParsing.ParseLoadFactor(factors, indexes), Is.EqualTo("very-high"));
        Assert.That(JourneyParsing.ParseLoadFactor(factors, indexes, true), Is.EqualTo("high"));
    }
}
