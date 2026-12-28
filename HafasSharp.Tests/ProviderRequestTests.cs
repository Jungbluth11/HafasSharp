using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using HafasSharp.Lib;
using HafasSharp.P;
using HafasSharp.P.Db;
using NUnit.Framework;

namespace HafasSharp.Tests;

public class ProviderRequestTests
{
    [TestCase("db", "checksum")]
    [TestCase("vor", "mic/mac")]
    [TestCase("vsn", "mic/mac")]
    [TestCase("sncb", null)]
    public async Task RefreshFormatsProviderContextAndSignsTheSentBody(string provider, string? signingMode)
    {
        using var handler = new RecordedResponseHandler("reconstruction");
        using var http = new HttpClient(handler);
        var profile = ProviderProfiles.Create(provider);
        var client = new HafasClient(profile, "HafasSharp fixture tests", http);
        var dbOptions = provider == "db" ? new JourneyOptions {Age = 24, LoyaltyCardId = 2, Tickets = true} : null;

        await client.RefreshJourneyJsonAsync("test-token", stopovers: true, dbOptions: dbOptions);

        var body = JsonNode.Parse(handler.Body!)!;
        var request = body["svcReqL"]![0]!;
        Assert.That(request["meth"]!.GetValue<string>(), Is.EqualTo("Reconstruction"));
        Assert.That(request["req"]!["getPasslist"]!.GetValue<bool>(), Is.True);
        if (provider == "sncb")
        {
            Assert.That(request["req"]!["ctxRecon"]!.GetValue<string>(), Is.EqualTo("test-token"));
            Assert.That(request["req"]!.AsObject().ContainsKey("outReconL"), Is.False);
        }
        else
        {
            Assert.That(request["req"]!["outReconL"]![0]!["ctx"]!.GetValue<string>(), Is.EqualTo("test-token"));
            Assert.That(request["req"]!.AsObject().ContainsKey("ctxRecon"), Is.False);
        }

        if (dbOptions is not null)
        {
            var tariff = request["req"]!["trfReq"]!;
            var expected = JsonNode.Parse("""{"jnyCl":2,"tvlrProf":[{"type":"Y","age":24,"redtnCard":2}],"cType":"PK","rType":"DB-PE"}""");
            Assert.That(JsonNode.DeepEquals(tariff, expected), Is.True, tariff.ToJsonString());
            Assert.That(request["cfg"]!["rtMode"]!.GetValue<string>(), Is.EqualTo(RoutingModes.Realtime));
            Assert.That(request["req"]!["getTariff"]!.GetValue<bool>(), Is.True);
        }

        var query = handler.RequestUri!.Query;
        if (signingMode is null)
        {
            Assert.That(query, Is.Empty);
            return;
        }

        var salt = profile.SaltIsHex ? Convert.FromHexString(profile.Salt!) : Encoding.UTF8.GetBytes(profile.Salt!);
        var bodyBytes = Encoding.UTF8.GetBytes(handler.Body!);
        if (signingMode == "checksum")
        {
            Assert.That(query, Is.EqualTo("?checksum=" + Hash(bodyBytes.Concat(salt))));
        }
        else
        {
            var mic = Hash(bodyBytes);
            var mac = Hash(Encoding.UTF8.GetBytes(mic).Concat(salt));
            Assert.That(query, Is.EqualTo($"?mic={mic}&mac={mac}"));
        }
    }

    [Test]
    public async Task PkpUsesItsProfileUserAgentAndRejectsUnsupportedRefresh()
    {
        using var handler = new RecordedResponseHandler("reconstruction");
        using var http = new HttpClient(handler);
        var client = new HafasClient(ProviderProfiles.Create("pkp"), "HafasSharp fixture tests", http);

        Assert.ThrowsAsync<NotSupportedException>(() => client.RefreshJourneyJsonAsync("test-token"));
        Assert.That(handler.RequestUri, Is.Null);
        await client.ServerInfoJsonAsync();
        Assert.That(handler.UserAgent, Does.StartWith("Dalvik/2.1.0 ("));
    }

    [Test]
    public async Task BvgRadarExtractsOccupancyAndKeepsOtherRemarks()
    {
        using var handler = new RecordedResponseHandler("bvg-radar");
        using var http = new HttpClient(handler);
        var client = new HafasClient(ProviderProfiles.Create("bvg"), "HafasSharp fixture tests", http);

        var radar = await client.RadarJsonAsync(52.6, 13.3, 52.4, 13.5, remarks: true);

        var stopover = radar!["movements"]![0]!["nextStopovers"]![0]!;
        Assert.That(stopover["occupancy"]!.GetValue<string>(), Is.EqualTo("medium"));
        Assert.That(stopover["remarks"]!.AsArray().Select(remark => remark!["code"]!.GetValue<string>()),
            Is.EqualTo(new[] {"wifi"}));
    }

    [TestCase(null, "eox")]
    [TestCase("de", "dox")]
    public async Task DbRefreshPreservesTicketPriceDetailsAndUsesRequestedLanguage(string? language, string endpoint)
    {
        using var handler = new RecordedResponseHandler("db-fare-details");
        using var http = new HttpClient(handler);
        var client = new HafasClient(ProviderProfiles.Create("db"), "HafasSharp fixture tests", http);

        var dbOptions = new JourneyOptions {Tickets = true, GenerateUnreliableTicketUrls = true};
        var requestOptions = new HafasRequestOptions {Language = language};
        var journey = (await client.RefreshJourneyJsonAsync("test-token", dbOptions: dbOptions,
            requestOptions: requestOptions))!["journey"]!;

        Assert.That(journey["tickets"]![0]!["priceObj"]!["amount"]!.GetValue<int>(), Is.EqualTo(1999));
        Assert.That(journey["price"]!["amount"]!.GetValue<decimal>(), Is.EqualTo(19.99m));
        Assert.That(journey["price"]!["hint"]!.GetValue<string>(), Is.EqualTo("Sparpreis"));
        var url = journey["tickets"]![0]!["url"]!.GetValue<string>();
        Assert.That(new Uri(url).AbsolutePath, Does.EndWith("/" + endpoint));
        Assert.That(url, Does.EndWith("shpCtx=fixture%2Bvalue+%7E*"));
    }

    [TestCase("station-board-invalid-date", typeof(HafasInvalidRequestException), "H9360",
        "H9360: journeys search: invalid date/time", "request-1", "HAFAS Kernel: Date outside of the timetable period.", "Fehler bei der Datumseingabe")]
    [TestCase("unmapped-service-error", typeof(HafasException), "UNKNOWN_TEST_CODE",
        "UNKNOWN_TEST_CODE: Envelope message", "request-2", "Service detail", "Description")]
    [TestCase("malformed-envelope", typeof(HafasException), null,
        "invalid/unsupported response structure", "request-3", null, null)]
    public void ProtocolErrorsPreserveServiceDetails(string fixture, Type type, string? code,
        string message, string responseId, string? serviceMessage, string? description)
    {
        using var handler = new RecordedResponseHandler(fixture);
        using var http = new HttpClient(handler);
        var client = new HafasClient(ProviderProfiles.Create("bvg"), "HafasSharp fixture tests", http);

        var error = (HafasException) Assert.ThrowsAsync(type, () => client.ArrivalsJsonAsync("900100001"))!;
        Assert.That(error.HafasCode, Is.EqualTo(code));
        Assert.That(error.Message, Is.EqualTo(message));
        Assert.That(error.HafasResponseId, Is.EqualTo(responseId));
        Assert.That(error.HafasMessage, Is.EqualTo(serviceMessage));
        Assert.That(error.HafasDescription, Is.EqualTo(description));
    }

    private static string Hash(IEnumerable<byte> value) => Convert.ToHexStringLower(MD5.HashData(value.ToArray()));

    private sealed class RecordedResponseHandler(string fixture) : HttpMessageHandler
    {
        public string? Body { get; private set; }
        public Uri? RequestUri { get; private set; }
        public string? UserAgent { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            RequestUri = request.RequestUri;
            UserAgent = request.Headers.UserAgent.ToString();
            var row = ProviderProfileTests.ReadFixture("provider-responses.json")
                .Single(item => item!["name"]!.GetValue<string>() == fixture);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(row!["response"]!.ToJsonString(), Encoding.UTF8, "application/json")
            };
        }
    }
}
