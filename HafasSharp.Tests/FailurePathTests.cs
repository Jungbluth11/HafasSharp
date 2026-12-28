using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Lib;
using HafasSharp.P;
using NUnit.Framework;

namespace HafasSharp.Tests;

public class FailurePathTests
{
    private static readonly DateTimeOffset When = new(2023, 10, 1, 10, 0, 0, TimeSpan.Zero);

    private static HafasClient Client(string profile = "bvg", string response = "{}", HttpStatusCode status = HttpStatusCode.OK,
        string contentType = "application/json")
    {
        return new(ProviderProfiles.Create(profile), "HafasSharp offline tests", new HttpClient(new Handler(response, status, contentType)));
    }

    [Test]
    public void InvalidCoordinatesIdentifyOffendingParameter()
    {
        using HafasClient client = Client();

        Assert.That(Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.NearbyAsync(91, 0))!.ParamName,
            Is.EqualTo("latitude"));
        Assert.That(Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.NearbyAsync(0, -181))!.ParamName,
            Is.EqualTo("longitude"));
        Assert.That(Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.NearbyAsync(0, 0, -1))!.ParamName,
            Is.EqualTo("distanceMeters"));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.NearbyAsync(0, 0, results: -1));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.LocationsAsync("a", -1));
        Assert.ThrowsAsync<ArgumentException>(() => client.NearbyAsync(new JsonObject()));
        Assert.ThrowsAsync<ArgumentException>(() => client.RadarAsync(new JsonObject()));
    }

    [TestCase(91, 0, 1, 1, "north")]
    [TestCase(1, -181, 0, 1, "west")]
    [TestCase(1, 0, -91, 1, "south")]
    [TestCase(1, 0, 0, 181, "east")]
    public void RadarRejectsOutOfRangeEdges(double north, double west, double south, double east, string parameter)
    {
        using HafasClient client = Client();

        ArgumentOutOfRangeException? error = Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => client.RadarAsync(north, west, south, east));

        Assert.That(error?.ParamName, Is.EqualTo(parameter));
    }

    [Test]
    public void RadarRejectsZeroAreaAndNonpositiveFrames()
    {
        using HafasClient client = Client();

        Assert.ThrowsAsync<ArgumentException>(() => client.RadarAsync(1, 0, 1, 1));
        Assert.ThrowsAsync<ArgumentException>(() => client.RadarAsync(1, 0, 0, 0));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.RadarAsync(1, 0, 0, 1, frames: 0));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.RadarAsync(1, 0, 0, 1, durationSeconds: 0));
    }

    [Test]
    public void InvalidJourneyCombinationsFailBeforeTransport()
    {
        using HafasClient client = Client();

        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.JourneysAsync("1", "2", transfers: -2));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.JourneysAsync("1", "2", transferTimeMinutes: -1));
        Assert.ThrowsAsync<ArgumentException>(() => client.JourneysAsync("1", "2", When, contextToken: "page"));
        Assert.ThrowsAsync<ArgumentException>(() => client.JourneysAsync("1", "2", walkingSpeed: "sprint"));
        Assert.ThrowsAsync<InvalidOperationException>(() => client.JourneysAsync("1", "2", dbOptions: new()));
        Assert.ThrowsAsync<InvalidOperationException>(() => client.RefreshJourneyAsync("token", dbOptions: new()));
        Assert.ThrowsAsync<ArgumentException>(() => client.TripsByNameAsync(operatorNames: [" "]));
        Assert.ThrowsAsync<ArgumentException>(() => client.StopAsync(new JsonObject {["type"] = "location"}));
        Assert.ThrowsAsync<ArgumentException>(() => client.ArrivalsAsync(new JsonObject {["type"] = "address"}));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.DeparturesAsync("1", durationMinutes: -1));
    }

    [Test]
    public void DbRequiresValidStationNumbersAndStopoverTimes()
    {
        using HafasClient db = Client("db");
        JsonObject destination = new() {["type"] = "station", ["id"] = "8011160"};
        JsonObject stopover = new() {["stop"] = "8011160", ["departure"] = "invalid"};

        Assert.ThrowsAsync<ArgumentException>(() => db.StopAsync("abc"));
        Assert.ThrowsAsync<ArgumentException>(() => db.JourneysFromTripAsync("t", stopover, destination));
        Assert.ThrowsAsync<ArgumentException>(() => db.JourneysFromTripAsync("t", stopover, new JsonObject()));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => db.JourneysFromTripAsync("t", "8011160", When, "8000105", -1));
        Assert.ThrowsAsync<NotSupportedException>(() => db.LinesAsync("ICE"));
    }

    [Test]
    public async Task EmptyServiceResponsesHaveOperationSpecificSemantics()
    {
        using HafasClient client = Client(response: """{"err":"OK","svcResL":[{"err":"OK","res":{}}]}""");

        Assert.ThrowsAsync<HafasException>(() => client.StopAsync("900100001"));
        Assert.ThrowsAsync<HafasException>(() => client.RefreshJourneyAsync("token"));
        Assert.ThrowsAsync<HafasException>(() => client.ReachableFromAsync("900100001"));
        Assert.That(await client.LocationsAsync("a"), Is.Empty);
        Assert.That(await client.NearbyAsync(52, 13), Is.Empty);
    }

    [Test]
    public void HttpFailureIsDistinctFromMalformedPayload()
    {
        using HafasClient unavailable = Client(status: HttpStatusCode.ServiceUnavailable);
        using HafasClient unsupported = Client(contentType: "image/png");
        using HafasClient malformed = Client(response: "{");
        using HafasClient empty = Client(response: "null");

        HttpRequestException? error = Assert.ThrowsAsync<HttpRequestException>(() => unavailable.ServerInfoAsync());

        Assert.That(error?.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
        Assert.ThrowsAsync<HafasException>(() => unsupported.ServerInfoAsync());
        Assert.CatchAsync<JsonException>(() => malformed.ServerInfoAsync());
        Assert.ThrowsAsync<HafasException>(() => empty.ServerInfoAsync());
    }

    [Test]
    public void CancellationPreventsInitialAttempt()
    {
        using CancellationTokenSource source = new();
        source.Cancel();
        Throttle throttle = new(1, TimeSpan.FromSeconds(1));

        Assert.CatchAsync<OperationCanceledException>(() => throttle.RunAsync(FailIfCalled, source.Token));
        Assert.CatchAsync<OperationCanceledException>(() => Retry.ExecuteAsync(FailIfCalled, cancellationToken: source.Token));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Throttle(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Throttle(1, TimeSpan.Zero));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Retry.ExecuteAsync(FailIfCalled, -1));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Retry.ExecuteAsync(FailIfCalled, factor: double.NaN));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Retry.ExecuteAsync(FailIfCalled, 1, TimeSpan.FromTicks(-1)));
    }

    [Test]
    public async Task RetryRecoversAfterTransientFailureAndStopsAtLimit()
    {
        AttemptCounter counter = new();

        int result = await Retry.ExecuteAsync(counter.SucceedOnThirdAttempt, 2, TimeSpan.Zero);

        Assert.That(result, Is.EqualTo(3));
        AttemptCounter exhausted = new();
        Assert.ThrowsAsync<IOException>(() => Retry.ExecuteAsync(exhausted.SucceedOnThirdAttempt, 1, TimeSpan.Zero));
        Assert.That(exhausted.Count, Is.EqualTo(2));
    }

    [Test]
    public async Task ThrottleReleasesExpiredSlots()
    {
        Throttle throttle = new(1, TimeSpan.FromMilliseconds(5));
        AttemptCounter counter = new();

        Assert.That(await throttle.RunAsync(counter.Increment), Is.EqualTo(1));
        Assert.That(await throttle.RunAsync(counter.Increment), Is.EqualTo(2));
    }

    [Test]
    public void DisabledProfileFeaturesFailBeforeHttp()
    {
        HafasProfile profile = new()
        {
            Endpoint = new("https://example.invalid/"),
            SupportsLines = false,
            SupportsRefreshJourney = false,
            SupportsRemarks = false,
            JourneysOutFrwd = false
        };
        using HttpClient http = new(new Handler("{}", HttpStatusCode.OK, "application/json"));
        using HafasClient client = new(profile, "HafasSharp offline tests", http);

        Assert.ThrowsAsync<NotSupportedException>(() => client.JourneysFromTripAsync("t", "1", When, "2"));
        Assert.ThrowsAsync<NotSupportedException>(() => client.RadarAsync(52, 13, 51, 14));
        Assert.ThrowsAsync<NotSupportedException>(() => client.ReachableFromAsync("1"));
        Assert.ThrowsAsync<NotSupportedException>(() => client.ReachableFromAsync(new JsonObject()));
        Assert.ThrowsAsync<NotSupportedException>(() => client.RemarksAsync());
        Assert.ThrowsAsync<NotSupportedException>(() => client.TripAsync("t"));
        Assert.ThrowsAsync<NotSupportedException>(() => client.RefreshJourneyAsync("token"));
        Assert.ThrowsAsync<NotSupportedException>(() => client.JourneysAsync("1", "2", arriveBy: true));
    }

    [Test]
    public void FutureStopoversAndInvalidSearchFiltersAreRejected()
    {
        using HafasClient client = Client();
        using HafasClient db = Client("db");
        DateTimeOffset future = DateTimeOffset.UtcNow.AddDays(1);

        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => db.JourneysFromTripAsync("t", "8000001", future, "8000002"));
        Assert.ThrowsAsync<ArgumentException>(() => client.JourneysAsync("1", "2", When, contextToken: "page"));
        Assert.ThrowsAsync<ArgumentException>(() => client.TripsByNameAsync(currentlyStoppingAt: " "));
        Assert.ThrowsAsync<ArgumentException>(() => client.TripsByNameAsync(lineName: " "));
        Assert.ThrowsAsync<ArgumentException>(() => client.JourneysAsync("1", "2", viaStationId: " "));
    }

    [Test]
    public void ReturningNullFromBodyTransformFailsBeforeSending()
    {
        using HafasClient client = Client();
        HafasRequestOptions options = new() {TransformRequestBody = RejectBody};

        Assert.ThrowsAsync<InvalidOperationException>(() => client.ServerInfoAsync(requestOptions: options));
    }

    [Test]
    public void ExpiredRequestsAreNeverRetried()
    {
        AttemptCounter counter = new();

        Assert.ThrowsAsync<ArgumentException>(() => Retry.ExecuteAsync(counter.InvalidRequest, 3, TimeSpan.Zero));
        Assert.That(counter.Count, Is.EqualTo(1));
    }

    private static JsonObject RejectBody(HafasRequestContext context, JsonObject request)
    {
        return null!;
    }

    [Test]
    public void ClientRejectsMissingProfileAndPlaceholderAgents()
    {
        HafasProfile profile = ProviderProfiles.Create("bvg");

        Assert.Throws<ArgumentNullException>(() => new HafasClient(null!, "offline tests"));
        Assert.Throws<ArgumentException>(() => new HafasClient(profile, "HAFAS-CLIENT-EXAMPLE"));
        Assert.Throws<ArgumentException>(() => ProviderProfiles.Create("unregistered-provider"));
    }

    [Test]
    public void ClientCanOwnItsTransportWithoutMakingAnHttpRequest()
    {
        HafasProfile profile = DefaultProfile.Create(new("https://example.invalid/"));

        using HafasClient client = new(profile, "HafasSharp offline tests");

        Assert.That(client.Profile, Is.SameAs(profile));
        Assert.Throws<InvalidOperationException>(() => Format.ProductsFilter.Format(profile));
    }

    [TestCase(-91, 0, 0, 1, "north")]
    [TestCase(1, 181, 0, 1, "west")]
    [TestCase(1, 0, 91, 1, "south")]
    [TestCase(1, 0, 0, -181, "east")]
    public void RadarValidatesOppositeCoordinateExtremes(double north, double west, double south, double east, string parameter)
    {
        using HafasClient client = Client();

        ArgumentOutOfRangeException? error = Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => client.RadarAsync(north, west, south, east));

        Assert.That(error?.ParamName, Is.EqualTo(parameter));
    }

    [Test]
    public void PagingAndInvalidViaAreMutuallyExclusiveWithSearchParameters()
    {
        using HafasClient client = Client();
        JsonObject station = new() {["type"] = "station", ["id"] = "1"};
        JsonObject destination = new() {["type"] = "stop", ["id"] = "2"};

        Assert.ThrowsAsync<ArgumentException>(() => client.JourneysAsync("1", "2", arriveBy: true, contextToken: "page"));
        Assert.ThrowsAsync<ArgumentException>(() => client.JourneysAsync(station, destination, via: new JsonObject()));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.NearbyAsync(-90.1, 13));
        Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.NearbyAsync(52, 181));
        Assert.ThrowsAsync<ArgumentException>(() => client.StopAsync(new JsonObject {["type"] = "stop", ["id"] = " "}));
    }

    [Test]
    public async Task MissingServicePayloadIsNullable()
    {
        using HafasClient client = Client(response: """{"err":"OK","svcResL":[{"err":"OK"}]}""");

        Assert.That(await client.SendAsync("ServerInfo", new(), true), Is.Null);
        Assert.That(await client.NearbyAsync(0, 0), Is.Empty);
        Assert.That(await client.LocationsAsync("a"), Is.Empty);
        Assert.That((await client.ArrivalsAsync("900100001"))?.Arrivals, Is.Empty);
        Assert.That((await client.TripsByNameAsync())?.Trips, Is.Empty);
        Assert.That((await client.RemarksAsync())?.Remarks, Is.Empty);
    }

    private static Task<int> FailIfCalled(CancellationToken token)
    {
        throw new AssertionException("Operation should not have started.");
    }

    private sealed class AttemptCounter
    {
        internal int Count { get; private set; }

        internal Task<int> Increment(CancellationToken cancellationToken)
        {
            Count++;

            return Task.FromResult(Count);
        }

        internal Task<int> InvalidRequest(CancellationToken cancellationToken)
        {
            Count++;

            throw new ArgumentException("Invalid input.");
        }

        internal Task<int> SucceedOnThirdAttempt(CancellationToken cancellationToken)
        {
            Count++;

            if (Count < 3)
            {
                throw new IOException("Temporary failure.");
            }

            return Task.FromResult(Count);
        }
    }

    private sealed class Handler(string response, HttpStatusCode status, string contentType) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(response, Encoding.UTF8, contentType)
            });
        }
    }
}
