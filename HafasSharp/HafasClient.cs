using System.Globalization;
using System.Net;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using HafasSharp.Format;
using HafasSharp.Lib;
using HafasSharp.Models;
using HafasSharp.P;
using HafasSharp.P.Bvg;
using HafasSharp.P.Db;
using HafasSharp.P.Vbb;
using HafasSharp.Parse;
using Journey = HafasSharp.Parse.Journey;
using JourneyParsing = HafasSharp.P.Db.JourneyParsing;
using Line = HafasSharp.Parse.Line;
using Location = HafasSharp.Format.Location;
using LocationParser = HafasSharp.Parse.Location;
using Movement = HafasSharp.Parse.Movement;
using TripParser = HafasSharp.Parse.Trip;

namespace HafasSharp;

/// <summary>Queries a HAFAS mgate endpoint and parses service responses into typed results.</summary>
/// <remarks>
///     Endpoint methods return structs by default. Use the JsonAsync variants for JSON and <c>SendAsync</c> for
///     direct mgate service calls.
/// </remarks>
public sealed class HafasClient : IDisposable
{
    private static readonly string UserAgentRandomizationId = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(3));

    private static readonly Lazy<X509Certificate2> KvbRootCertificate = new(() =>
        LoadEmbeddedCertificate("HafasSharp.P.Kvb.digicert-global-root-g2.crt.pem"));

    private static readonly Lazy<X509Certificate2> KvbIntermediateCertificate = new(() =>
        LoadEmbeddedCertificate("HafasSharp.P.Kvb.thawte-tls-rsa-ca-g1.crt.pem"));


    private readonly HttpClient _httpClient;

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly bool _ownsHttpClient;

    /// <summary>Gets the profile used for requests and response parsing.</summary>
    public HafasProfile Profile { get; }

    /// <summary>Gets the configured HTTP user agent.</summary>
    public string UserAgent { get; }

    /// <summary>Creates a client for the selected HAFAS provider.</summary>
    /// <param name="profile">The provider profile.</param>
    /// <param name="userAgent">An HTTP user agent that identifies your application and provides contact information.</param>
    /// <param name="httpClient">The HTTP client to use, or <see langword="null" /> to create one owned by this instance.</param>
    /// <exception cref="ArgumentNullException">The profile or user agent is null.</exception>
    /// <exception cref="ArgumentException">The profile is invalid or the user agent is blank or a placeholder.</exception>
    public HafasClient(HafasProfile profile, string userAgent, HttpClient? httpClient = null)
    {
        Profile = profile ?? throw new ArgumentNullException(nameof(profile));
        ValidateProfile.Validate(Profile);
        ArgumentException.ThrowIfNullOrWhiteSpace(userAgent);

        if (new[] {"my-awesome-program", "hafas-client-example", "link-to-your-project-or-email"}
            .Contains(userAgent, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Set a User-Agent that tells API operators how to contact you.", nameof(userAgent));
        }

        UserAgent = userAgent;
        _httpClient = httpClient ?? CreateHttpClient(Profile);
        _ownsHttpClient = httpClient is null;
    }

    /// <summary>Disposes the HTTP client if this instance created it.</summary>
    public void Dispose()
    {
        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }

    /// <summary>Returns the built-in <c>ArrivalsResult</c> model for this operation.</summary>
    public async Task<ArrivalsResult?> ArrivalsAsync(string stationId, DateTimeOffset? when = null, int durationMinutes = 10,
        int? results = null, CancellationToken cancellationToken = default, bool remarks = true, string? lineId = null,
        string? directionId = null, bool includeRelatedStations = true, bool stopovers = false,
        IReadOnlyDictionary<string, bool>? products = null, bool subStops = true, bool entrances = true,
        bool linesOfStops = false, HafasRequestOptions? requestOptions = null, bool firstClass = false,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await ArrivalsJsonAsync(stationId, when, durationMinutes, results, cancellationToken, remarks, lineId, directionId,
                    includeRelatedStations, stopovers, products, subStops, entrances, linesOfStops, requestOptions, firstClass)
                .ConfigureAwait(false);

        return result?.Deserialize<ArrivalsResult>(StructResult.Options);
    }

    /// <summary>Returns the built-in <c>ArrivalsResult</c> model for this operation.</summary>
    public async Task<ArrivalsResult?> ArrivalsAsync(JsonObject station, DateTimeOffset? when = null, int durationMinutes = 10,
        int? results = null, CancellationToken cancellationToken = default, bool remarks = true, string? lineId = null,
        string? directionId = null, bool includeRelatedStations = true, bool stopovers = false,
        IReadOnlyDictionary<string, bool>? products = null, bool subStops = true, bool entrances = true,
        bool linesOfStops = false, HafasRequestOptions? requestOptions = null, bool firstClass = false,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await ArrivalsJsonAsync(station, when, durationMinutes, results, cancellationToken, remarks, lineId, directionId,
                    includeRelatedStations, stopovers, products, subStops, entrances, linesOfStops, requestOptions, firstClass)
                .ConfigureAwait(false);

        return result?.Deserialize<ArrivalsResult>(StructResult.Options);
    }

    /// <summary>Queries a station's arrival board.</summary>
    /// <param name="stationId">The provider's station or stop ID.</param>
    /// <param name="when">The query time, or <see langword="null" /> to use the current time.</param>
    /// <param name="durationMinutes">The search window in minutes.</param>
    /// <param name="results">The maximum number of results, or <see langword="null" /> to omit the limit.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="remarks">Whether to include parsed remarks.</param>
    /// <param name="lineId">A line ID to filter by, if supplied.</param>
    /// <param name="directionId">A destination station ID to filter by, if supplied.</param>
    /// <param name="includeRelatedStations">Whether to include equivalent stations when supported by the provider.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <param name="products">Product overrides keyed by product ID. Omitted entries use the profile defaults.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <param name="firstClass">Whether to use first-class occupancy on profiles that provide class-specific data.</param>
    /// <returns>A task whose result is an object containing <c>arrivals</c> and <c>realtimeDataUpdatedAt</c>.</returns>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public Task<JsonNode?> ArrivalsJsonAsync(string stationId, DateTimeOffset? when = null, int durationMinutes = 10,
        int? results = null, CancellationToken cancellationToken = default, bool remarks = true,
        string? lineId = null, string? directionId = null, bool includeRelatedStations = true, bool stopovers = false,
        IReadOnlyDictionary<string, bool>? products = null, bool subStops = true, bool entrances = true,
        bool linesOfStops = false, HafasRequestOptions? requestOptions = null, bool firstClass = false)
    {
        return StationBoardAsync(stationId, "ARR", when, durationMinutes, results, cancellationToken, remarks,
            lineId, directionId, includeRelatedStations, stopovers, products, subStops, entrances, linesOfStops, requestOptions,
            firstClass);
    }

    /// <summary>Queries a station's arrival board.</summary>
    /// <param name="station">A parsed location with type <c>station</c> or <c>stop</c>.</param>
    /// <param name="when">The query time, or <see langword="null" /> to use the current time.</param>
    /// <param name="durationMinutes">The search window in minutes.</param>
    /// <param name="results">The maximum number of results, or <see langword="null" /> to omit the limit.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="remarks">Whether to include parsed remarks.</param>
    /// <param name="lineId">A line ID to filter by, if supplied.</param>
    /// <param name="directionId">A destination station ID to filter by, if supplied.</param>
    /// <param name="includeRelatedStations">Whether to include equivalent stations when supported by the provider.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <param name="products">Product overrides keyed by product ID. Omitted entries use the profile defaults.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <param name="firstClass">Whether to use first-class occupancy on profiles that provide class-specific data.</param>
    /// <returns>A task whose result is an object containing <c>arrivals</c> and <c>realtimeDataUpdatedAt</c>.</returns>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public Task<JsonNode?> ArrivalsJsonAsync(JsonObject station, DateTimeOffset? when = null, int durationMinutes = 10,
        int? results = null, CancellationToken cancellationToken = default, bool remarks = true,
        string? lineId = null, string? directionId = null, bool includeRelatedStations = true, bool stopovers = false,
        IReadOnlyDictionary<string, bool>? products = null, bool subStops = true, bool entrances = true,
        bool linesOfStops = false, HafasRequestOptions? requestOptions = null, bool firstClass = false)
    {
        return StationBoardAsync(GetStationId(station), "ARR", when, durationMinutes, results, cancellationToken, remarks,
            lineId, directionId, includeRelatedStations, stopovers, products, subStops, entrances, linesOfStops, requestOptions,
            firstClass);
    }

    /// <summary>Returns the built-in <c>DeparturesResult</c> model for this operation.</summary>
    public async Task<DeparturesResult?> DeparturesAsync(string stationId, DateTimeOffset? when = null, int durationMinutes = 10,
        int? results = null, CancellationToken cancellationToken = default, bool remarks = true, string? lineId = null,
        string? directionId = null, bool includeRelatedStations = true, bool stopovers = false,
        IReadOnlyDictionary<string, bool>? products = null, bool subStops = true, bool entrances = true,
        bool linesOfStops = false, HafasRequestOptions? requestOptions = null, bool firstClass = false,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await DeparturesJsonAsync(stationId, when, durationMinutes, results, cancellationToken, remarks, lineId, directionId,
                    includeRelatedStations, stopovers, products, subStops, entrances, linesOfStops, requestOptions, firstClass)
                .ConfigureAwait(false);

        return result?.Deserialize<DeparturesResult>(StructResult.Options);
    }

    /// <summary>Returns the built-in <c>DeparturesResult</c> model for this operation.</summary>
    public async Task<DeparturesResult?> DeparturesAsync(JsonObject station, DateTimeOffset? when = null,
        int durationMinutes = 10,
        int? results = null, CancellationToken cancellationToken = default, bool remarks = true, string? lineId = null,
        string? directionId = null, bool includeRelatedStations = true, bool stopovers = false,
        IReadOnlyDictionary<string, bool>? products = null, bool subStops = true, bool entrances = true,
        bool linesOfStops = false, HafasRequestOptions? requestOptions = null, bool firstClass = false,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await DeparturesJsonAsync(station, when, durationMinutes, results, cancellationToken, remarks, lineId, directionId,
                    includeRelatedStations, stopovers, products, subStops, entrances, linesOfStops, requestOptions, firstClass)
                .ConfigureAwait(false);

        return result?.Deserialize<DeparturesResult>(StructResult.Options);
    }

    /// <summary>Queries a station's departure board.</summary>
    /// <param name="stationId">The provider's station or stop ID.</param>
    /// <param name="when">The query time, or <see langword="null" /> to use the current time.</param>
    /// <param name="durationMinutes">The search window in minutes.</param>
    /// <param name="results">The maximum number of results, or <see langword="null" /> to omit the limit.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="remarks">Whether to include parsed remarks.</param>
    /// <param name="lineId">A line ID to filter by, if supplied.</param>
    /// <param name="directionId">A destination station ID to filter by, if supplied.</param>
    /// <param name="includeRelatedStations">Whether to include equivalent stations when supported by the provider.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <param name="products">Product overrides keyed by product ID. Omitted entries use the profile defaults.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <param name="firstClass">Whether to use first-class occupancy on profiles that provide class-specific data.</param>
    /// <returns>A task whose result is an object containing <c>departures</c> and <c>realtimeDataUpdatedAt</c>.</returns>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public Task<JsonNode?> DeparturesJsonAsync(string stationId, DateTimeOffset? when = null, int durationMinutes = 10,
        int? results = null, CancellationToken cancellationToken = default, bool remarks = true,
        string? lineId = null, string? directionId = null, bool includeRelatedStations = true, bool stopovers = false,
        IReadOnlyDictionary<string, bool>? products = null, bool subStops = true, bool entrances = true,
        bool linesOfStops = false, HafasRequestOptions? requestOptions = null, bool firstClass = false)
    {
        return StationBoardAsync(stationId, "DEP", when, durationMinutes, results, cancellationToken, remarks,
            lineId, directionId, includeRelatedStations, stopovers, products, subStops, entrances, linesOfStops, requestOptions,
            firstClass);
    }

    /// <summary>Queries a station's departure board.</summary>
    /// <param name="station">A parsed location with type <c>station</c> or <c>stop</c>.</param>
    /// <param name="when">The query time, or <see langword="null" /> to use the current time.</param>
    /// <param name="durationMinutes">The search window in minutes.</param>
    /// <param name="results">The maximum number of results, or <see langword="null" /> to omit the limit.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="remarks">Whether to include parsed remarks.</param>
    /// <param name="lineId">A line ID to filter by, if supplied.</param>
    /// <param name="directionId">A destination station ID to filter by, if supplied.</param>
    /// <param name="includeRelatedStations">Whether to include equivalent stations when supported by the provider.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <param name="products">Product overrides keyed by product ID. Omitted entries use the profile defaults.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <param name="firstClass">Whether to use first-class occupancy on profiles that provide class-specific data.</param>
    /// <returns>A task whose result is an object containing <c>departures</c> and <c>realtimeDataUpdatedAt</c>.</returns>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public Task<JsonNode?> DeparturesJsonAsync(JsonObject station, DateTimeOffset? when = null, int durationMinutes = 10,
        int? results = null, CancellationToken cancellationToken = default, bool remarks = true,
        string? lineId = null, string? directionId = null, bool includeRelatedStations = true, bool stopovers = false,
        IReadOnlyDictionary<string, bool>? products = null, bool subStops = true, bool entrances = true,
        bool linesOfStops = false, HafasRequestOptions? requestOptions = null, bool firstClass = false)
    {
        return StationBoardAsync(GetStationId(station), "DEP", when, durationMinutes, results, cancellationToken, remarks,
            lineId, directionId, includeRelatedStations, stopovers, products, subStops, entrances, linesOfStops, requestOptions,
            firstClass);
    }

    /// <summary>Returns the built-in <c>JourneysResult</c> model for this operation.</summary>
    public async Task<JourneysResult?> JourneysAsync(string fromStationId, string toStationId, DateTimeOffset? departure = null,
        bool arriveBy = false, int transfers = -1, int transferTimeMinutes = 0, int? results = null, bool stopovers = false,
        bool polylines = false, string? contextToken = null, CancellationToken cancellationToken = default,
        JourneyOptions? dbOptions = null, bool remarks = true, IReadOnlyDictionary<string, bool>? products = null,
        string walkingSpeed = "normal", string? accessibility = "none", bool scheduledDays = false, bool bike = false,
        string? viaStationId = null, bool startWithWalking = true, bool tickets = false, bool subStops = true,
        bool entrances = true, HafasRequestOptions? requestOptions = null, bool linesOfStops = false,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await JourneysJsonAsync(fromStationId, toStationId, departure, arriveBy, transfers, transferTimeMinutes, results,
                    stopovers, polylines, contextToken, cancellationToken, dbOptions, remarks, products, walkingSpeed,
                    accessibility,
                    scheduledDays, bike, viaStationId, startWithWalking, tickets, subStops, entrances, requestOptions,
                    linesOfStops)
                .ConfigureAwait(false);

        return result is JsonArray {Count: 0}
            ? new JourneysResult {Journeys = []}
            : result?.Deserialize<JourneysResult>(StructResult.Options);
    }

    /// <summary>Returns the built-in <c>JourneysResult</c> model for this operation.</summary>
    public async Task<JourneysResult?> JourneysAsync(JsonObject from, JsonObject to, DateTimeOffset? departure = null,
        bool arriveBy = false, int transfers = -1, int transferTimeMinutes = 0, int? results = null, bool stopovers = false,
        bool polylines = false, string? contextToken = null, CancellationToken cancellationToken = default,
        JourneyOptions? dbOptions = null, bool remarks = true, IReadOnlyDictionary<string, bool>? products = null,
        string walkingSpeed = "normal", string? accessibility = "none", bool scheduledDays = false, bool bike = false,
        JsonObject? via = null, bool startWithWalking = true, bool tickets = false, bool subStops = true, bool entrances = true,
        HafasRequestOptions? requestOptions = null, bool linesOfStops = false, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await JourneysJsonAsync(from, to, departure, arriveBy, transfers, transferTimeMinutes, results, stopovers, polylines,
                contextToken, cancellationToken, dbOptions, remarks, products, walkingSpeed, accessibility, scheduledDays, bike,
                via, startWithWalking, tickets, subStops, entrances, requestOptions, linesOfStops).ConfigureAwait(false);

        return result is JsonArray {Count: 0}
            ? new JourneysResult {Journeys = []}
            : result?.Deserialize<JourneysResult>(StructResult.Options);
    }

    /// <summary>Returns the built-in <c>JourneysResult</c> model for this operation.</summary>
    public async Task<JourneysResult?> JourneysFromTripAsync(string tripId, string previousStopId,
        DateTimeOffset departureAtPreviousStop, string destinationId, int transferTimeMinutes = 0, bool stopovers = false,
        bool tickets = false, bool polylines = false, CancellationToken cancellationToken = default,
        JourneyOptions? dbOptions = null, bool remarks = true, IReadOnlyDictionary<string, bool>? products = null,
        bool scheduledDays = false, string? accessibility = "none", bool subStops = true, bool entrances = true,
        HafasRequestOptions? requestOptions = null, bool linesOfStops = false, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await JourneysFromTripJsonAsync(tripId, previousStopId, departureAtPreviousStop, destinationId, transferTimeMinutes,
                stopovers, tickets, polylines, cancellationToken, dbOptions, remarks, products, scheduledDays, accessibility,
                subStops, entrances, requestOptions, linesOfStops).ConfigureAwait(false);

        return result is JsonArray {Count: 0}
            ? new JourneysResult {Journeys = []}
            : result?.Deserialize<JourneysResult>(StructResult.Options);
    }

    /// <summary>Returns the built-in <c>JourneysResult</c> model for this operation.</summary>
    public async Task<JourneysResult?> JourneysFromTripAsync(string tripId, JsonObject previousStopover, JsonObject destination,
        int transferTimeMinutes = 0, bool stopovers = false, bool tickets = false, bool polylines = false,
        CancellationToken cancellationToken = default, JourneyOptions? dbOptions = null, bool remarks = true,
        IReadOnlyDictionary<string, bool>? products = null, bool scheduledDays = false, string? accessibility = "none",
        bool subStops = true, bool entrances = true, HafasRequestOptions? requestOptions = null, bool linesOfStops = false,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await JourneysFromTripJsonAsync(tripId, previousStopover, destination, transferTimeMinutes, stopovers, tickets,
                polylines, cancellationToken, dbOptions, remarks, products, scheduledDays, accessibility, subStops, entrances,
                requestOptions, linesOfStops).ConfigureAwait(false);

        return result is JsonArray {Count: 0}
            ? new JourneysResult {Journeys = []}
            : result?.Deserialize<JourneysResult>(StructResult.Options);
    }

    /// <summary>Searches for connections to a destination while continuing from an existing trip.</summary>
    /// <param name="tripId">The existing trip's provider ID.</param>
    /// <param name="previousStopId">The ID of a stop already passed on the trip.</param>
    /// <param name="departureAtPreviousStop">The departure time at that stop, which cannot be in the future.</param>
    /// <param name="destinationId">The provider's destination station or stop ID.</param>
    /// <param name="transferTimeMinutes">The minimum transfer time in minutes.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <param name="tickets">Whether to request fares and ticket offers.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="dbOptions">DB-specific routing and fare options. Requires the DB profile.</param>
    /// <param name="remarks">Whether to include parsed remarks.</param>
    /// <param name="products">Product overrides keyed by product ID. Omitted entries use the profile defaults.</param>
    /// <param name="scheduledDays">Whether to include scheduled service dates.</param>
    /// <param name="accessibility">The accessibility filter (<c>none</c>, <c>partial</c>, or <c>complete</c>).</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <returns>
    ///     A task whose result is an object containing <c>journeys</c> and <c>realtimeDataUpdatedAt</c>, or an empty
    ///     array if the provider omits the journey list.
    /// </returns>
    /// <exception cref="NotSupportedException">The selected profile does not support this operation.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The previous departure is in the future or the transfer time is negative.</exception>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public async Task<JsonNode?> JourneysFromTripJsonAsync(string tripId, string previousStopId,
        DateTimeOffset departureAtPreviousStop, string destinationId, int transferTimeMinutes = 0,
        bool stopovers = false, bool tickets = false, bool polylines = false,
        CancellationToken cancellationToken = default, JourneyOptions? dbOptions = null,
        bool remarks = true, IReadOnlyDictionary<string, bool>? products = null, bool scheduledDays = false,
        string? accessibility = "none", bool subStops = true, bool entrances = true,
        HafasRequestOptions? requestOptions = null, bool linesOfStops = false)
    {
        if (!Profile.SupportsJourneysFromTrip)
        {
            throw new NotSupportedException($"Provider '{Profile.ProviderName}' does not support journeys from a trip.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(tripId);
        ArgumentException.ThrowIfNullOrWhiteSpace(previousStopId);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationId);
        ValidateStationId(previousStopId, nameof(previousStopId));
        ValidateStationId(destinationId, nameof(destinationId));

        if (departureAtPreviousStop > DateTimeOffset.Now)
        {
            throw new ArgumentOutOfRangeException(nameof(departureAtPreviousStop),
                "The previous stop departure must be in the past.");
        }

        if (transferTimeMinutes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(transferTimeMinutes));
        }

        TimeZoneInfo timeZone = LuxonTimezones.For(Profile);
        JsonArray journeyFilters = DefaultProductFilter(products);
        JsonObject? accessibilityFilter = Filters.AccessibilityJson(accessibility ?? "");

        if (accessibilityFilter is not null)
        {
            journeyFilters.Add(accessibilityFilter);
        }

        JsonObject request = RequestFormatting.FormatJourneysFromTripRequestJson(tripId,
            previousStopId, departureAtPreviousStop, destinationId, transferTimeMinutes, stopovers, tickets,
            polylines, timeZone, journeyFilters);

        if (dbOptions is not null && !Profile.IsDbProfile)
        {
            throw new InvalidOperationException("DB journey options require the DB provider profile.");
        }

        if (Profile.IsDbProfile)
        {
            dbOptions ??= new();

            if (tickets)
            {
                dbOptions = dbOptions with {Tickets = true};
            }

            JourneyRequestFormatting.Apply(request, dbOptions);
        }

        JsonObject? response =
            await SendServiceRequestAsync(request, cancellationToken, requestOptions, polylines)
                .ConfigureAwait(false) as JsonObject;

        if (response?["outConL"] is not JsonArray connections)
        {
            return new JsonArray();
        }

        JsonArray? locations = response?["common"]?["locL"] as JsonArray;
        JsonArray journeys = [];

        foreach (JsonObject connection in connections.OfType<JsonObject>())
        {
            JsonObject journey = ParseJourneyResult(connection, locations, stopovers, remarks, dbOptions?.FirstClass == true,
                response?["common"]?["tcocL"] as JsonArray, response?["fpB"]?.ToString(), response?["fpE"]?.ToString(),
                scheduledDays, dbOptions, subStops, entrances, linesOfStops, requestOptions?.Language);

            SliceJourneyFromTrip(journey, tripId, previousStopId);
            journeys.Add(journey);
        }

        return new JsonObject {["journeys"] = journeys, ["realtimeDataUpdatedAt"] = Timestamp(response?["planrtTS"])};
    }

    /// <summary>Searches for connections to a destination while continuing from an existing trip.</summary>
    /// <param name="tripId">The existing trip's provider ID.</param>
    /// <param name="previousStopover">A parsed stopover with a stop ID and a past <c>departure</c> or <c>plannedDeparture</c>.</param>
    /// <param name="destination">A parsed destination with type <c>station</c> or <c>stop</c>.</param>
    /// <param name="transferTimeMinutes">The minimum transfer time in minutes.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <param name="tickets">Whether to request fares and ticket offers.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="dbOptions">DB-specific routing and fare options. Requires the DB profile.</param>
    /// <param name="remarks">Whether to include parsed remarks.</param>
    /// <param name="products">Product overrides keyed by product ID. Omitted entries use the profile defaults.</param>
    /// <param name="scheduledDays">Whether to include scheduled service dates.</param>
    /// <param name="accessibility">The accessibility filter (<c>none</c>, <c>partial</c>, or <c>complete</c>).</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <returns>
    ///     A task whose result is an object containing <c>journeys</c> and <c>realtimeDataUpdatedAt</c>, or an empty
    ///     array if the provider omits the journey list.
    /// </returns>
    /// <exception cref="NotSupportedException">The selected profile does not support this operation.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The previous departure is in the future or the transfer time is negative.</exception>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public Task<JsonNode?> JourneysFromTripJsonAsync(string tripId, JsonObject previousStopover, JsonObject destination,
        int transferTimeMinutes = 0, bool stopovers = false, bool tickets = false, bool polylines = false,
        CancellationToken cancellationToken = default, JourneyOptions? dbOptions = null,
        bool remarks = true, IReadOnlyDictionary<string, bool>? products = null, bool scheduledDays = false,
        string? accessibility = "none", bool subStops = true, bool entrances = true,
        HafasRequestOptions? requestOptions = null, bool linesOfStops = false)
    {
        ArgumentNullException.ThrowIfNull(previousStopover);
        ArgumentNullException.ThrowIfNull(destination);

        if (destination["type"]?.ToString() is not ("station" or "stop"))
        {
            throw new ArgumentException("The destination must be a station or stop.", nameof(destination));
        }

        JsonNode? previousStop = previousStopover["stop"];

        string? previousStopId = previousStop is JsonObject stopObject
            ? stopObject["id"]?.ToString()
            : previousStop?.ToString();

        ArgumentException.ThrowIfNullOrWhiteSpace(previousStopId, nameof(previousStopover));

        string? departureText = previousStopover["departure"]?.ToString() ?? previousStopover["plannedDeparture"]?.ToString();

        if (!DateTimeOffset.TryParse(departureText, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal, out DateTimeOffset departureAtPreviousStop))
        {
            throw new ArgumentException("The stopover must contain a valid departure or plannedDeparture.",
                nameof(previousStopover));
        }

        string? destinationId = destination["id"]?.ToString();
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationId, nameof(destination));

        return JourneysFromTripJsonAsync(tripId, previousStopId, departureAtPreviousStop, destinationId,
            transferTimeMinutes, stopovers, tickets, polylines, cancellationToken, dbOptions,
            remarks, products, scheduledDays, accessibility, subStops, entrances, requestOptions, linesOfStops);
    }

    /// <summary>Searches for public transport connections.</summary>
    /// <param name="fromStationId">The provider's origin station ID.</param>
    /// <param name="toStationId">The provider's destination station ID.</param>
    /// <param name="departure">
    ///     The departure time, or the arrival deadline when <paramref name="arriveBy" /> is set. Uses the
    ///     current time when omitted for a new search.
    /// </param>
    /// <param name="arriveBy">Whether to search by arrival deadline. Requires provider support.</param>
    /// <param name="transfers">The maximum number of transfers. Use <c>-1</c> for the provider default.</param>
    /// <param name="transferTimeMinutes">The minimum transfer time in minutes.</param>
    /// <param name="results">The maximum number of results, or <see langword="null" /> to omit the limit.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="contextToken">
    ///     An earlier or later search reference. Supply it without an explicit departure time or
    ///     arrival deadline.
    /// </param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="dbOptions">DB-specific routing and fare options. Requires the DB profile.</param>
    /// <param name="remarks">Whether to include parsed journey remarks.</param>
    /// <param name="products">Product overrides keyed by product ID. Omitted entries use the profile defaults.</param>
    /// <param name="walkingSpeed">The walking speed (<c>slow</c>, <c>normal</c>, or <c>fast</c>) for supporting profiles.</param>
    /// <param name="accessibility">The accessibility filter (<c>none</c>, <c>partial</c>, or <c>complete</c>).</param>
    /// <param name="scheduledDays">Whether to include scheduled service dates.</param>
    /// <param name="bike">Whether to require bicycle carriage.</param>
    /// <param name="viaStationId">An optional intermediate station ID.</param>
    /// <param name="startWithWalking">Whether to allow an initial walking leg.</param>
    /// <param name="tickets">Whether to request fares and ticket offers.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <returns>
    ///     A task whose result is an object containing <c>journeys</c>, <c>earlierRef</c>, <c>laterRef</c>, and
    ///     <c>realtimeDataUpdatedAt</c>, or an empty array if the provider omits the journey list.
    /// </returns>
    /// <exception cref="NotSupportedException">The selected profile does not support arrival-time searches.</exception>
    /// <exception cref="ArgumentException">
    ///     A paging token was combined with an explicit time or arrival deadline, or the
    ///     search options are invalid.
    /// </exception>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public Task<JsonNode?> JourneysJsonAsync(string fromStationId, string toStationId, DateTimeOffset? departure = null,
        bool arriveBy = false, int transfers = -1, int transferTimeMinutes = 0, int? results = null,
        bool stopovers = false, bool polylines = false, string? contextToken = null,
        CancellationToken cancellationToken = default,
        JourneyOptions? dbOptions = null, bool remarks = true,
        IReadOnlyDictionary<string, bool>? products = null, string walkingSpeed = "normal", string? accessibility = "none",
        bool scheduledDays = false, bool bike = false, string? viaStationId = null,
        bool startWithWalking = true, bool tickets = false, bool subStops = true, bool entrances = true,
        HafasRequestOptions? requestOptions = null, bool linesOfStops = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fromStationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(toStationId);
        ValidateStationId(fromStationId, nameof(fromStationId));
        ValidateStationId(toStationId, nameof(toStationId));

        if (viaStationId is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(viaStationId);
        }

        if (viaStationId is not null)
        {
            ValidateStationId(viaStationId, nameof(viaStationId));
        }

        return JourneysCoreAsync(Station.FormatJson(fromStationId), Station.FormatJson(toStationId), departure, arriveBy,
            transfers, transferTimeMinutes, results, stopovers, polylines, contextToken, cancellationToken,
            dbOptions, remarks, products, walkingSpeed, accessibility, scheduledDays, bike,
            string.IsNullOrWhiteSpace(viaStationId) ? null : new JsonObject {["loc"] = Station.FormatJson(viaStationId)},
            startWithWalking, tickets, subStops, entrances, requestOptions, linesOfStops);
    }

    /// <summary>Searches for public transport connections.</summary>
    /// <param name="from">The parsed origin station, stop, address, or point of interest.</param>
    /// <param name="to">The parsed destination station, stop, address, or point of interest.</param>
    /// <param name="departure">
    ///     The departure time, or the arrival deadline when <paramref name="arriveBy" /> is set. Uses the
    ///     current time when omitted for a new search.
    /// </param>
    /// <param name="arriveBy">Whether to search by arrival deadline. Requires provider support.</param>
    /// <param name="transfers">The maximum number of transfers. Use <c>-1</c> for the provider default.</param>
    /// <param name="transferTimeMinutes">The minimum transfer time in minutes.</param>
    /// <param name="results">The maximum number of results, or <see langword="null" /> to omit the limit.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="contextToken">
    ///     An earlier or later search reference. Supply it without an explicit departure time or
    ///     arrival deadline.
    /// </param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="dbOptions">DB-specific routing and fare options. Requires the DB profile.</param>
    /// <param name="remarks">Whether to include parsed journey remarks.</param>
    /// <param name="products">Product overrides keyed by product ID. Omitted entries use the profile defaults.</param>
    /// <param name="walkingSpeed">The walking speed (<c>slow</c>, <c>normal</c>, or <c>fast</c>) for supporting profiles.</param>
    /// <param name="accessibility">The accessibility filter (<c>none</c>, <c>partial</c>, or <c>complete</c>).</param>
    /// <param name="scheduledDays">Whether to include scheduled service dates.</param>
    /// <param name="bike">Whether to require bicycle carriage.</param>
    /// <param name="via">An optional parsed intermediate location.</param>
    /// <param name="startWithWalking">Whether to allow an initial walking leg.</param>
    /// <param name="tickets">Whether to request fares and ticket offers.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <returns>
    ///     A task whose result is an object containing <c>journeys</c>, <c>earlierRef</c>, <c>laterRef</c>, and
    ///     <c>realtimeDataUpdatedAt</c>, or an empty array if the provider omits the journey list.
    /// </returns>
    /// <exception cref="NotSupportedException">The selected profile does not support arrival-time searches.</exception>
    /// <exception cref="ArgumentException">
    ///     A paging token was combined with an explicit time or arrival deadline, or the
    ///     search options are invalid.
    /// </exception>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public Task<JsonNode?> JourneysJsonAsync(JsonObject from, JsonObject to, DateTimeOffset? departure = null,
        bool arriveBy = false, int transfers = -1, int transferTimeMinutes = 0, int? results = null,
        bool stopovers = false, bool polylines = false, string? contextToken = null,
        CancellationToken cancellationToken = default,
        JourneyOptions? dbOptions = null, bool remarks = true,
        IReadOnlyDictionary<string, bool>? products = null, string walkingSpeed = "normal", string? accessibility = "none",
        bool scheduledDays = false, bool bike = false, JsonObject? via = null,
        bool startWithWalking = true, bool tickets = false, bool subStops = true, bool entrances = true,
        HafasRequestOptions? requestOptions = null, bool linesOfStops = false)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        JsonObject formattedFrom = FormatJourneyLocation(from, nameof(from));
        JsonObject formattedTo = FormatJourneyLocation(to, nameof(to));
        JsonObject? formattedVia = via is null ? null : new JsonObject {["loc"] = FormatJourneyLocation(via, nameof(via))};

        return JourneysCoreAsync(formattedFrom, formattedTo, departure, arriveBy, transfers, transferTimeMinutes,
            results, stopovers, polylines, contextToken, cancellationToken, dbOptions, remarks, products,
            walkingSpeed, accessibility, scheduledDays, bike, formattedVia, startWithWalking, tickets, subStops, entrances,
            requestOptions, linesOfStops);
    }

    /// <summary>Returns the built-in <c>LinesResult</c> model for this operation.</summary>
    public async Task<LinesResult?> LinesAsync(string query, CancellationToken cancellationToken = default,
        HafasRequestOptions? requestOptions = null, bool linesOfStops = false, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await LinesJsonAsync(query, cancellationToken, requestOptions, linesOfStops).ConfigureAwait(false);

        return result is JsonArray {Count: 0}
            ? new LinesResult {Lines = []}
            : result?.Deserialize<LinesResult>(StructResult.Options);
    }

    /// <summary>Searches for lines by name or number.</summary>
    /// <param name="query">The search text.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <returns>A task whose result is an object containing <c>lines</c> and <c>realtimeDataUpdatedAt</c>.</returns>
    /// <exception cref="NotSupportedException">The selected profile does not support this operation.</exception>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public async Task<JsonNode?> LinesJsonAsync(string query, CancellationToken cancellationToken = default,
        HafasRequestOptions? requestOptions = null, bool linesOfStops = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);

        if (!Profile.SupportsLines)
        {
            throw new NotSupportedException($"Provider '{Profile.ProviderName}' does not support line search.");
        }

        JsonObject? response =
            await SendServiceRequestAsync(RequestFormatting.FormatLinesRequestJson(query), cancellationToken, requestOptions)
                .ConfigureAwait(false) as JsonObject;

        JsonObject? common = response?["common"] as JsonObject;
        JsonArray? directions = common?["dirL"] as JsonArray;
        JsonArray? locations = common?["locL"] as JsonArray;
        JsonArray lines = [];

        if (response?["lineL"] is not JsonArray rawLines)
        {
            return lines;
        }

        foreach (JsonObject rawLine in rawLines.OfType<JsonObject>())
        {
            JsonObject line = Line.ParseJson(rawLine["line"] as JsonObject, Profile) ?? [];
            line["id"] = rawLine["lineId"]?.DeepClone();
            line.Remove("fahrtNr");

            if (rawLine["dirRefL"] is JsonArray refs && directions is not null)
            {
                JsonArray parsedDirections = [];

                foreach (JsonNode? reference in refs)
                {
                    if (int.TryParse(reference?.ToString(), out int index) && index >= 0 && index < directions.Count)
                    {
                        parsedDirections.Add(directions[index]?["txt"]?.DeepClone());
                    }
                }

                line["directions"] = parsedDirections;
            }
            else
            {
                line["directions"] = null;
            }

            if (rawLine["jnyL"] is JsonArray trips)
            {
                JsonArray parsedTrips = [];

                foreach (JsonObject trip in trips.OfType<JsonObject>())
                {
                    ResolveDetailedLocationReferences(trip, locations, false, false, linesOfStops);
                    JsonObject parsedTrip = TripParser.ParseJson(trip, LuxonTimezones.For(Profile), locations);

                    if (Profile.ProviderName == "bvg")
                    {
                        Parsing.ApplyTripHooks(parsedTrip);
                    }

                    parsedTrips.Add(parsedTrip);
                }

                line["trips"] = parsedTrips;
            }
            else
            {
                line["trips"] = null;
            }

            lines.Add(line);
        }

        return new JsonObject {["lines"] = lines, ["realtimeDataUpdatedAt"] = Timestamp(response?["planrtTS"])};
    }

    /// <summary>Returns the built-in <c>Stop[]</c> model for this operation.</summary>
    public async Task<Stop[]?> LocationsAsync(string query, int results = 5, bool fuzzy = true, bool stops = true,
        bool addresses = true, bool poi = true, CancellationToken cancellationToken = default, bool subStops = true,
        bool entrances = true, bool linesOfStops = false, HafasRequestOptions? requestOptions = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await LocationsJsonAsync(query, results, fuzzy, stops, addresses, poi, cancellationToken, subStops, entrances,
                linesOfStops, requestOptions).ConfigureAwait(false);

        return result?.Deserialize<Stop[]>(StructResult.Options);
    }

    /// <summary>Searches for stations, addresses, and points of interest by name.</summary>
    /// <param name="query">The search text.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="fuzzy">Whether to allow approximate matches.</param>
    /// <param name="stops">Whether to include stations and stops.</param>
    /// <param name="addresses">Whether to include addresses.</param>
    /// <param name="poi">Whether to include points of interest.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <returns>A task whose result is an array of parsed locations.</returns>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public async Task<JsonNode?> LocationsJsonAsync(string query, int results = 5, bool fuzzy = true, bool stops = true,
        bool addresses = true, bool poi = true, CancellationToken cancellationToken = default,
        bool subStops = true, bool entrances = true, bool linesOfStops = false,
        HafasRequestOptions? requestOptions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);

        if (results < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(results));
        }

        JsonNode? response =
            await SendServiceRequestAsync(
                RequestFormatting.FormatLocationsRequestJson(query, results, fuzzy, stops, addresses, poi),
                cancellationToken, requestOptions).ConfigureAwait(false);

        JsonArray? matches = response?["match"]?["locL"] as JsonArray;

        return ParseLocations(matches, response?["common"]?["locL"] as JsonArray, subStops, entrances, linesOfStops);
    }

    /// <summary>Returns the built-in <c>Stop[]</c> model for this operation.</summary>
    public async Task<Stop[]?> NearbyAsync(double latitude, double longitude, int? distanceMeters = null,
        int results = 8, CancellationToken cancellationToken = default, IReadOnlyDictionary<string, bool>? products = null,
        bool stops = true, bool poi = false, bool subStops = true, bool entrances = true, bool linesOfStops = false,
        HafasRequestOptions? requestOptions = null, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await NearbyJsonAsync(latitude, longitude, distanceMeters, results, cancellationToken, products, stops, poi, subStops,
                entrances, linesOfStops, requestOptions).ConfigureAwait(false);

        return result?.Deserialize<Stop[]>(StructResult.Options);
    }

    /// <summary>Returns the built-in <c>Stop[]</c> model for this operation.</summary>
    public async Task<Stop[]?> NearbyAsync(JsonObject location, int? distanceMeters = null, int results = 8,
        CancellationToken cancellationToken = default, IReadOnlyDictionary<string, bool>? products = null, bool stops = true,
        bool poi = false, bool subStops = true, bool entrances = true, bool linesOfStops = false,
        HafasRequestOptions? requestOptions = null, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await NearbyJsonAsync(location, distanceMeters, results, cancellationToken, products, stops, poi, subStops, entrances,
                linesOfStops, requestOptions).ConfigureAwait(false);

        return result?.Deserialize<Stop[]>(StructResult.Options);
    }

    /// <summary>Searches for locations around a geographic point.</summary>
    /// <param name="latitude">The latitude in decimal degrees.</param>
    /// <param name="longitude">The longitude in decimal degrees.</param>
    /// <param name="distanceMeters">The search radius in meters. Use <see langword="null" /> or zero for no limit.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="products">Product overrides keyed by product ID. Omitted entries use the profile defaults.</param>
    /// <param name="stops">Whether to include stations and stops.</param>
    /// <param name="poi">Whether to include points of interest.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <returns>A task whose result is an array of parsed locations with distance information when available.</returns>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public async Task<JsonNode?> NearbyJsonAsync(double latitude, double longitude, int? distanceMeters = null, int results = 8,
        CancellationToken cancellationToken = default, IReadOnlyDictionary<string, bool>? products = null,
        bool stops = true, bool poi = false, bool subStops = true, bool entrances = true, bool linesOfStops = false,
        HafasRequestOptions? requestOptions = null)
    {
        if (latitude is < -90 or > 90)
        {
            throw new ArgumentOutOfRangeException(nameof(latitude));
        }

        if (longitude is < -180 or > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(longitude));
        }

        if (distanceMeters is < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(distanceMeters));
        }

        if (results < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(results));
        }

        JsonNode? response = await SendServiceRequestAsync(RequestFormatting.FormatNearbyRequestJson(latitude, longitude,
            distanceMeters,
            results, stops, poi, DefaultProductFilter(products)), cancellationToken, requestOptions).ConfigureAwait(false);

        JsonArray? commonLocations = response?["common"]?["locL"] as JsonArray;
        JsonArray parsedLocations = [];

        if (response?["locL"] is JsonArray nearbyLocations)
        {
            foreach (JsonObject rawLocation in nearbyLocations.OfType<JsonObject>())
            {
                JsonObject? location = ParseLocation(rawLocation, commonLocations, subStops, entrances, linesOfStops);

                if (location is null)
                {
                    continue;
                }

                if (rawLocation["dist"] is JsonNode distance)
                {
                    location["distance"] = distance.DeepClone();
                }

                parsedLocations.Add(location);
            }
        }

        while (parsedLocations.Count > results)
        {
            parsedLocations.RemoveAt(parsedLocations.Count - 1);
        }

        return parsedLocations;
    }

    /// <summary>Searches for locations around a geographic point.</summary>
    /// <param name="location">The parsed location containing numeric <c>latitude</c> and <c>longitude</c>.</param>
    /// <param name="distanceMeters">The search radius in meters. Use <see langword="null" /> or zero for no limit.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="products">Product overrides keyed by product ID. Omitted entries use the profile defaults.</param>
    /// <param name="stops">Whether to include stations and stops.</param>
    /// <param name="poi">Whether to include points of interest.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <returns>A task whose result is an array of parsed locations with distance information when available.</returns>
    /// <exception cref="ArgumentException">The location does not contain numeric coordinates.</exception>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public Task<JsonNode?> NearbyJsonAsync(JsonObject location, int? distanceMeters = null, int results = 8,
        CancellationToken cancellationToken = default, IReadOnlyDictionary<string, bool>? products = null,
        bool stops = true, bool poi = false, bool subStops = true, bool entrances = true, bool linesOfStops = false,
        HafasRequestOptions? requestOptions = null)
    {
        ArgumentNullException.ThrowIfNull(location);
        JsonObject coordinateSource = location["location"] as JsonObject ?? location;

        if (!TryCoordinate(coordinateSource["latitude"], out double latitude) ||
            !TryCoordinate(coordinateSource["longitude"], out double longitude))
        {
            throw new ArgumentException("The location must contain latitude and longitude coordinates.", nameof(location));
        }

        return NearbyJsonAsync(latitude, longitude, distanceMeters, results, cancellationToken, products,
            stops, poi, subStops, entrances, linesOfStops, requestOptions);
    }

    /// <summary>Returns the built-in <c>RadarResult</c> model for this operation.</summary>
    public async Task<RadarResult?> RadarAsync(double north, double west, double south, double east, DateTimeOffset? when = null,
        double durationSeconds = 30, int frames = 3, int results = 256, string? journeyId = null,
        CancellationToken cancellationToken = default, IReadOnlyDictionary<string, bool>? products = null, bool polylines = true,
        bool subStops = true, bool entrances = true, HafasRequestOptions? requestOptions = null, bool linesOfStops = false,
        bool remarks = false, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await RadarJsonAsync(north, west, south, east, when, durationSeconds, frames, results, journeyId, cancellationToken,
                products, polylines, subStops, entrances, requestOptions, linesOfStops, remarks).ConfigureAwait(false);

        return result is JsonArray {Count: 0}
            ? new RadarResult {Movements = []}
            : result?.Deserialize<RadarResult>(StructResult.Options);
    }

    /// <summary>Returns the built-in <c>RadarResult</c> model for this operation.</summary>
    public async Task<RadarResult?> RadarAsync(JsonObject boundingBox, DateTimeOffset? when = null, double durationSeconds = 30,
        int frames = 3, int results = 256, string? journeyId = null, CancellationToken cancellationToken = default,
        IReadOnlyDictionary<string, bool>? products = null, bool polylines = true, bool subStops = true, bool entrances = true,
        HafasRequestOptions? requestOptions = null, bool linesOfStops = false, bool remarks = false,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await RadarJsonAsync(boundingBox, when, durationSeconds, frames, results, journeyId, cancellationToken, products,
                polylines, subStops, entrances, requestOptions, linesOfStops, remarks).ConfigureAwait(false);

        return result is JsonArray {Count: 0}
            ? new RadarResult {Movements = []}
            : result?.Deserialize<RadarResult>(StructResult.Options);
    }

    /// <summary>Queries vehicle movements within a geographic bounding box.</summary>
    /// <param name="north">The northern latitude in decimal degrees.</param>
    /// <param name="west">The western longitude in decimal degrees.</param>
    /// <param name="south">The southern latitude in decimal degrees.</param>
    /// <param name="east">The eastern longitude in decimal degrees.</param>
    /// <param name="when">The query time, or <see langword="null" /> to use the current time.</param>
    /// <param name="durationSeconds">The observation window in seconds.</param>
    /// <param name="frames">The number of position frames requested.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="journeyId">An optional provider trip ID to restrict the search to.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="products">Product overrides keyed by product ID. Omitted entries use the profile defaults.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <param name="remarks">Whether to include parsed remarks.</param>
    /// <returns>
    ///     A task whose result is an object containing <c>movements</c> and <c>realtimeDataUpdatedAt</c>, or an empty
    ///     array if the provider omits movement data.
    /// </returns>
    /// <exception cref="NotSupportedException">The selected profile does not support this operation.</exception>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public async Task<JsonNode?> RadarJsonAsync(double north, double west, double south, double east,
        DateTimeOffset? when = null, double durationSeconds = 30, int frames = 3, int results = 256,
        string? journeyId = null, CancellationToken cancellationToken = default,
        IReadOnlyDictionary<string, bool>? products = null, bool polylines = true,
        bool subStops = true, bool entrances = true, HafasRequestOptions? requestOptions = null,
        bool linesOfStops = false, bool remarks = false)
    {
        if (!Profile.SupportsRadar)
        {
            throw new NotSupportedException($"Provider '{Profile.ProviderName}' does not support radar queries.");
        }

        ValidateBounds(north, west, south, east);

        if (durationSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        }

        if (frames <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(frames));
        }

        TimeZoneInfo timeZone = LuxonTimezones.For(Profile);

        JsonObject? response = await SendServiceRequestAsync(RequestFormatting.FormatRadarRequestJson(north, west, south, east,
                when ?? DateTimeOffset.Now, durationSeconds, frames, results, timeZone, DefaultProductFilter(products),
                journeyId),
            cancellationToken, requestOptions, polylines).ConfigureAwait(false) as JsonObject;

        if (response?["jnyL"] is not JsonArray rawMovements)
        {
            return new JsonArray();
        }

        JsonArray? locations = response?["common"]?["locL"] as JsonArray;
        JsonArray movements = [];

        foreach (JsonObject movement in rawMovements.OfType<JsonObject>())
        {
            ResolveDetailedLocationReferences(movement, locations, subStops, entrances, linesOfStops);
            JsonObject parsedMovement = Movement.ParseJson(movement, timeZone, locations, polylines, remarks, linesOfStops);
            MovementParsing.Apply(Profile.ProviderName, parsedMovement);
            movements.Add(parsedMovement);
        }

        return new JsonObject {["movements"] = movements, ["realtimeDataUpdatedAt"] = Timestamp(response?["planrtTS"])};
    }

    /// <summary>Queries vehicle movements within a geographic bounding box.</summary>
    /// <param name="boundingBox">
    ///     A JSON object with numeric <c>north</c>, <c>west</c>, <c>south</c>, and <c>east</c>
    ///     coordinates.
    /// </param>
    /// <param name="when">The query time, or <see langword="null" /> to use the current time.</param>
    /// <param name="durationSeconds">The observation window in seconds.</param>
    /// <param name="frames">The number of position frames requested.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="journeyId">An optional provider trip ID to restrict the search to.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="products">Product overrides keyed by product ID. Omitted entries use the profile defaults.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <param name="remarks">Whether to include parsed remarks.</param>
    /// <returns>
    ///     A task whose result is an object containing <c>movements</c> and <c>realtimeDataUpdatedAt</c>, or an empty
    ///     array if the provider omits movement data.
    /// </returns>
    /// <exception cref="NotSupportedException">The selected profile does not support this operation.</exception>
    /// <exception cref="ArgumentException">The bounding box is missing coordinates or its opposite edges coincide.</exception>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public Task<JsonNode?> RadarJsonAsync(JsonObject boundingBox, DateTimeOffset? when = null,
        double durationSeconds = 30, int frames = 3, int results = 256, string? journeyId = null,
        CancellationToken cancellationToken = default, IReadOnlyDictionary<string, bool>? products = null,
        bool polylines = true, bool subStops = true, bool entrances = true,
        HafasRequestOptions? requestOptions = null, bool linesOfStops = false, bool remarks = false)
    {
        ArgumentNullException.ThrowIfNull(boundingBox);

        if (!TryCoordinate(boundingBox["north"], out double north) ||
            !TryCoordinate(boundingBox["west"], out double west) ||
            !TryCoordinate(boundingBox["south"], out double south) ||
            !TryCoordinate(boundingBox["east"], out double east))
        {
            throw new ArgumentException("The bounding box must contain numeric north, west, south, and east values.",
                nameof(boundingBox));
        }

        return RadarJsonAsync(north, west, south, east, when, durationSeconds, frames, results,
            journeyId, cancellationToken, products, polylines, subStops, entrances, requestOptions,
            linesOfStops, remarks);
    }

    /// <summary>Returns the built-in <c>ReachableResult</c> model for this operation.</summary>
    public async Task<ReachableResult?> ReachableFromAsync(string stationId, DateTimeOffset? when = null,
        int? maxDurationMinutes = 20,
        int maxTransfers = 5, CancellationToken cancellationToken = default, IReadOnlyDictionary<string, bool>? products = null,
        bool subStops = true, bool entrances = true, bool polylines = false, HafasRequestOptions? requestOptions = null,
        bool linesOfStops = false, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await ReachableFromJsonAsync(stationId, when, maxDurationMinutes, maxTransfers, cancellationToken, products, subStops,
                entrances, polylines, requestOptions, linesOfStops).ConfigureAwait(false);

        return result?.Deserialize<ReachableResult>(StructResult.Options);
    }

    /// <summary>Returns the built-in <c>ReachableResult</c> model for this operation.</summary>
    public async Task<ReachableResult?> ReachableFromAsync(JsonObject address, DateTimeOffset? when = null,
        int? maxDurationMinutes = 20, int maxTransfers = 5, CancellationToken cancellationToken = default,
        IReadOnlyDictionary<string, bool>? products = null, bool subStops = true, bool entrances = true, bool polylines = false,
        HafasRequestOptions? requestOptions = null, bool linesOfStops = false, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await ReachableFromJsonAsync(address, when, maxDurationMinutes, maxTransfers, cancellationToken, products, subStops,
                entrances, polylines, requestOptions, linesOfStops).ConfigureAwait(false);

        return result?.Deserialize<ReachableResult>(StructResult.Options);
    }

    /// <summary>Searches for stops reachable from the starting location.</summary>
    /// <param name="stationId">The provider's station or stop ID.</param>
    /// <param name="when">The query time, or <see langword="null" /> to use the current time.</param>
    /// <param name="maxDurationMinutes">The maximum journey duration in minutes, or <see langword="null" /> for no limit.</param>
    /// <param name="maxTransfers">The maximum number of transfers.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="products">Product overrides keyed by product ID. Omitted entries use the profile defaults.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <returns>A task whose result is an object containing <c>reachable</c> and <c>realtimeDataUpdatedAt</c>.</returns>
    /// <exception cref="NotSupportedException">The selected profile does not support this operation.</exception>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public Task<JsonNode?> ReachableFromJsonAsync(string stationId, DateTimeOffset? when = null,
        int? maxDurationMinutes = 20, int maxTransfers = 5, CancellationToken cancellationToken = default,
        IReadOnlyDictionary<string, bool>? products = null, bool subStops = true, bool entrances = true,
        bool polylines = false, HafasRequestOptions? requestOptions = null, bool linesOfStops = false)
    {
        if (!Profile.SupportsReachableFrom)
        {
            throw new NotSupportedException($"Provider '{Profile.ProviderName}' does not support reachable-area queries.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(stationId);
        ValidateStationId(stationId, nameof(stationId));

        return ReachableFromCoreAsync(Station.FormatJson(stationId), when, maxDurationMinutes, maxTransfers,
            cancellationToken, products, subStops, entrances, polylines, requestOptions, linesOfStops);
    }

    /// <summary>Searches for stops reachable from the starting location.</summary>
    /// <param name="address">The parsed starting station, stop, address, or point of interest.</param>
    /// <param name="when">The query time, or <see langword="null" /> to use the current time.</param>
    /// <param name="maxDurationMinutes">The maximum journey duration in minutes, or <see langword="null" /> for no limit.</param>
    /// <param name="maxTransfers">The maximum number of transfers.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="products">Product overrides keyed by product ID. Omitted entries use the profile defaults.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <returns>A task whose result is an object containing <c>reachable</c> and <c>realtimeDataUpdatedAt</c>.</returns>
    /// <exception cref="NotSupportedException">The selected profile does not support this operation.</exception>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public Task<JsonNode?> ReachableFromJsonAsync(JsonObject address, DateTimeOffset? when = null,
        int? maxDurationMinutes = 20, int maxTransfers = 5, CancellationToken cancellationToken = default,
        IReadOnlyDictionary<string, bool>? products = null, bool subStops = true, bool entrances = true,
        bool polylines = false, HafasRequestOptions? requestOptions = null, bool linesOfStops = false)
    {
        ArgumentNullException.ThrowIfNull(address);

        if (!Profile.SupportsReachableFrom)
        {
            throw new NotSupportedException($"Provider '{Profile.ProviderName}' does not support reachable-area queries.");
        }

        return ReachableFromCoreAsync(FormatJourneyLocation(address, nameof(address)), when, maxDurationMinutes,
            maxTransfers, cancellationToken, products, subStops, entrances, polylines, requestOptions, linesOfStops);
    }

    /// <summary>Returns the built-in <c>JourneyResult</c> model for this operation.</summary>
    public async Task<JourneyResult?> RefreshJourneyAsync(string contextToken, bool stopovers = false, bool polylines = false,
        bool tickets = false, CancellationToken cancellationToken = default, JourneyOptions? dbOptions = null,
        bool remarks = true, bool scheduledDays = false, bool subStops = true, bool entrances = true,
        HafasRequestOptions? requestOptions = null, bool linesOfStops = false, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await RefreshJourneyJsonAsync(contextToken, stopovers, polylines, tickets, cancellationToken, dbOptions, remarks,
                scheduledDays, subStops, entrances, requestOptions, linesOfStops).ConfigureAwait(false);

        return result?.Deserialize<JourneyResult>(StructResult.Options);
    }

    /// <summary>Reconstructs a previously returned journey using its refresh token.</summary>
    /// <param name="contextToken">The reconstruction token of the previously returned journey.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="tickets">Whether to request fares and ticket offers.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="dbOptions">DB-specific routing and fare options. Requires the DB profile.</param>
    /// <param name="remarks">Whether to include parsed remarks.</param>
    /// <param name="scheduledDays">Whether to include scheduled service dates.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <returns>A task whose result is an object containing <c>journey</c> and <c>realtimeDataUpdatedAt</c>.</returns>
    /// <exception cref="NotSupportedException">The selected profile does not support this operation.</exception>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public async Task<JsonNode?> RefreshJourneyJsonAsync(string contextToken, bool stopovers = false, bool polylines = false,
        bool tickets = false, CancellationToken cancellationToken = default,
        JourneyOptions? dbOptions = null, bool remarks = true, bool scheduledDays = false,
        bool subStops = true, bool entrances = true, HafasRequestOptions? requestOptions = null,
        bool linesOfStops = false)
    {
        if (!Profile.SupportsRefreshJourney)
        {
            throw new NotSupportedException($"Provider '{Profile.ProviderName}' does not support journey refresh.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(contextToken);

        JsonObject request = RequestFormatting.FormatRefreshJourneyRequestJson(contextToken, stopovers,
            polylines, tickets || dbOptions?.Tickets == true, Profile.RefreshJourneyUseOutReconL);

        if (dbOptions is not null && !Profile.IsDbProfile)
        {
            throw new InvalidOperationException("DB journey options require the DB provider profile.");
        }

        if (Profile.IsDbProfile)
        {
            dbOptions ??= new();

            if (tickets)
            {
                dbOptions = dbOptions with {Tickets = true};
            }

            JourneyRequestFormatting.Apply(request, dbOptions, true);
        }

        JsonObject? response =
            await SendServiceRequestAsync(request, cancellationToken, requestOptions, polylines)
                .ConfigureAwait(false) as JsonObject;

        JsonArray? locations = response?["common"]?["locL"] as JsonArray;
        JsonObject? rawJourney = response?["outConL"]?[0] as JsonObject;

        if (rawJourney is null)
        {
            throw new HafasException("Invalid response: expected outConL[0].");
        }

        return new JsonObject
        {
            ["journey"] = ParseJourneyResult(rawJourney, locations, stopovers, remarks, dbOptions?.FirstClass == true,
                response?["common"]?["tcocL"] as JsonArray, response?["fpB"]?.ToString(), response?["fpE"]?.ToString(),
                scheduledDays, dbOptions, subStops, entrances, linesOfStops, requestOptions?.Language),
            ["realtimeDataUpdatedAt"] = Timestamp(response?["planrtTS"])
        };
    }

    /// <summary>Returns the built-in <c>RemarksResult</c> model for this operation.</summary>
    public async Task<RemarksResult?> RemarksAsync(DateTimeOffset? from = null, DateTimeOffset? to = null, int? results = 100,
        bool polylines = false, CancellationToken cancellationToken = default,
        IReadOnlyDictionary<string, bool>? products = null, HafasRequestOptions? requestOptions = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await RemarksJsonAsync(from, to, results, polylines, cancellationToken, products, requestOptions)
                .ConfigureAwait(false);

        return result?.Deserialize<RemarksResult>(StructResult.Options);
    }

    /// <summary>Searches for service notices and disruption messages.</summary>
    /// <param name="from">The start of the search window, or the current time if omitted.</param>
    /// <param name="to">The end of the search window, if supplied.</param>
    /// <param name="results">The maximum number of results, or <see langword="null" /> to omit the limit.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="products">Product overrides keyed by product ID. Omitted entries use the profile defaults.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <returns>A task whose result is an object containing <c>remarks</c> and <c>realtimeDataUpdatedAt</c>.</returns>
    /// <exception cref="NotSupportedException">The selected profile does not support this operation.</exception>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public async Task<JsonNode?> RemarksJsonAsync(DateTimeOffset? from = null, DateTimeOffset? to = null, int? results = 100,
        bool polylines = false, CancellationToken cancellationToken = default,
        IReadOnlyDictionary<string, bool>? products = null, HafasRequestOptions? requestOptions = null)
    {
        if (!Profile.SupportsRemarks)
        {
            throw new NotSupportedException($"Provider '{Profile.ProviderName}' does not support remarks search.");
        }

        TimeZoneInfo timeZone = LuxonTimezones.For(Profile);

        JsonObject? response = await SendServiceRequestAsync(RequestFormatting.FormatRemarksRequestJson(
                from ?? DateTimeOffset.Now,
                to,
                results, polylines, timeZone, products is null ? null : DefaultProductFilter(products),
                Profile.RemarksGetPolyline),
            cancellationToken, requestOptions, polylines).ConfigureAwait(false) as JsonObject;

        JsonArray remarks = [];

        if (response?["msgL"] is JsonArray rawRemarks)
        {
            foreach (JsonObject remark in rawRemarks.OfType<JsonObject>())
            {
                remarks.Add(Warning.ParseJson(remark, Profile, response));
            }
        }

        return new JsonObject {["remarks"] = remarks, ["realtimeDataUpdatedAt"] = Timestamp(response?["planrtTS"])};
    }

    /// <summary>Returns the built-in <c>ServiceResponse</c> model for this operation.</summary>
    public async Task<ServiceResponse?> SendAsync(string method, JsonObject request, bool includePolylineEncoding = false,
        CancellationToken cancellationToken = default, HafasRequestOptions? requestOptions = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? payload = await SendJsonAsync(method, request, includePolylineEncoding, cancellationToken, requestOptions)
            .ConfigureAwait(false);

        return payload is null ? null : new ServiceResponse(payload.Deserialize<JsonElement>());
    }

    /// <summary>Sends an mgate service request to the selected mgate endpoint.</summary>
    /// <param name="method">The HAFAS mgate method name.</param>
    /// <param name="request">The mgate <c>req</c> payload. Pass a JSON object with no parent.</param>
    /// <param name="includePolylineEncoding">Whether to request the <c>GPA</c> polyline encoding.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <returns>
    ///     A task whose result is the <c>res</c> payload of the first service result, with shared references resolved, or
    ///     <see langword="null" /> if it has no payload.
    /// </returns>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public async Task<JsonNode?> SendJsonAsync(string method, JsonObject request, bool includePolylineEncoding = false,
        CancellationToken cancellationToken = default, HafasRequestOptions? requestOptions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(method);
        ArgumentNullException.ThrowIfNull(request);
        JsonObject serviceRequest = new() {["meth"] = method, ["req"] = request};

        if (includePolylineEncoding)
        {
            serviceRequest["cfg"] = new JsonObject {["polyEnc"] = "GPA"};
        }

        return await SendServiceRequestAsync(serviceRequest, cancellationToken, requestOptions, includePolylineEncoding)
            .ConfigureAwait(false);
    }

    /// <summary>Returns the built-in <c>ServerInfo</c> model for this operation.</summary>
    public async Task<ServerInfo?> ServerInfoAsync(bool versionInfo = true, CancellationToken cancellationToken = default,
        HafasRequestOptions? requestOptions = null, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await ServerInfoJsonAsync(versionInfo, cancellationToken, requestOptions).ConfigureAwait(false);

        return result?.Deserialize<ServerInfo>(StructResult.Options);
    }

    /// <summary>Retrieves timetable coverage and server information.</summary>
    /// <param name="versionInfo">Whether to request HCI version information.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <returns>
    ///     A task whose result is an object containing <c>hciVersion</c>, <c>timetableStart</c>, <c>timetableEnd</c>,
    ///     <c>serverTime</c>, and <c>realtimeDataUpdatedAt</c>.
    /// </returns>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public async Task<JsonNode?> ServerInfoJsonAsync(bool versionInfo = true, CancellationToken cancellationToken = default,
        HafasRequestOptions? requestOptions = null)
    {
        JsonObject? response =
            await SendJsonAsync("ServerInfo", new() {["getVersionInfo"] = versionInfo}, false, cancellationToken, requestOptions)
                .ConfigureAwait(false) as JsonObject;

        string? serverTime = null;

        if (response?["sD"] is JsonNode date && response["sT"] is JsonNode time)
        {
            serverTime = DateTimeParser.Parse(date.ToString(), time.ToString(), LuxonTimezones.For(Profile))
                .ToString("yyyy-MM-dd'T'HH:mm:sszzz");
        }

        return new JsonObject
        {
            ["hciVersion"] = response?["hciVersion"]?.DeepClone(),
            ["timetableStart"] = response?["fpB"]?.DeepClone(),
            ["timetableEnd"] = response?["fpE"]?.DeepClone(),
            ["serverTime"] = serverTime,
            ["realtimeDataUpdatedAt"] = Timestamp(response?["planrtTS"])
        };
    }

    /// <summary>Returns the built-in <c>Stop</c> model for this operation.</summary>
    public async Task<Stop?> StopAsync(string stopId, CancellationToken cancellationToken = default, bool subStops = true,
        bool entrances = true, bool linesOfStops = false, HafasRequestOptions? requestOptions = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await StopJsonAsync(stopId, cancellationToken, subStops, entrances, linesOfStops, requestOptions)
                .ConfigureAwait(false);

        return result?.Deserialize<Stop>(StructResult.Options);
    }

    /// <summary>Returns the built-in <c>Stop</c> model for this operation.</summary>
    public async Task<Stop?> StopAsync(JsonObject stop, CancellationToken cancellationToken = default, bool subStops = true,
        bool entrances = true, bool linesOfStops = false, HafasRequestOptions? requestOptions = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await StopJsonAsync(stop, cancellationToken, subStops, entrances, linesOfStops, requestOptions).ConfigureAwait(false);

        return result?.Deserialize<Stop>(StructResult.Options);
    }

    /// <summary>Fetches details for a station or stop.</summary>
    /// <param name="stopId">The provider's station or stop ID.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <returns>A task whose result is the parsed location.</returns>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public async Task<JsonNode?> StopJsonAsync(string stopId, CancellationToken cancellationToken = default,
        bool subStops = true, bool entrances = true, bool linesOfStops = false,
        HafasRequestOptions? requestOptions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stopId);
        ValidateStationId(stopId, nameof(stopId));

        JsonNode? response =
            await SendServiceRequestAsync(RequestFormatting.FormatStopRequestJson(stopId), cancellationToken, requestOptions)
                .ConfigureAwait(false);

        JsonObject? location = response?["locL"]?[0] as JsonObject;

        if (location is null)
        {
            throw new HafasException("Invalid response: expected locL[0].");
        }

        return ParseLocation(location, response?["common"]?["locL"] as JsonArray, subStops, entrances, linesOfStops);
    }

    /// <summary>Fetches details for a station or stop.</summary>
    /// <param name="stop">A parsed location with type <c>station</c> or <c>stop</c>.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <returns>A task whose result is the parsed location.</returns>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public Task<JsonNode?> StopJsonAsync(JsonObject stop, CancellationToken cancellationToken = default,
        bool subStops = true, bool entrances = true, bool linesOfStops = false,
        HafasRequestOptions? requestOptions = null)
    {
        ArgumentNullException.ThrowIfNull(stop);

        if (stop["type"]?.ToString() is not ("station" or "stop"))
        {
            throw new ArgumentException("The location must be a station or stop.", nameof(stop));
        }

        string? stopId = stop["id"]?.ToString();
        ArgumentException.ThrowIfNullOrWhiteSpace(stopId, nameof(stop));

        return StopJsonAsync(stopId, cancellationToken, subStops, entrances, linesOfStops, requestOptions);
    }

    /// <summary>Returns the built-in <c>TripResult</c> model for this operation.</summary>
    public async Task<TripResult?> TripAsync(string journeyId, bool polyline = false,
        CancellationToken cancellationToken = default,
        bool scheduledDays = false, bool stopovers = true, bool remarks = true, bool subStops = true, bool entrances = true,
        HafasRequestOptions? requestOptions = null, bool linesOfStops = false, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await TripJsonAsync(journeyId, polyline, cancellationToken, scheduledDays, stopovers, remarks, subStops, entrances,
                requestOptions, linesOfStops).ConfigureAwait(false);

        return result?.Deserialize<TripResult>(StructResult.Options);
    }

    /// <summary>Fetches the details of a single vehicle trip.</summary>
    /// <param name="journeyId">The provider's trip ID.</param>
    /// <param name="polyline">Whether to include route geometry.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="scheduledDays">Whether to include scheduled service dates.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <param name="remarks">Whether to include parsed remarks.</param>
    /// <param name="subStops">Whether to include sub-stops in parsed locations.</param>
    /// <param name="entrances">Whether to include entrances in parsed locations.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <returns>A task whose result is an object containing <c>trip</c> and <c>realtimeDataUpdatedAt</c>.</returns>
    /// <exception cref="NotSupportedException">The selected profile does not support this operation.</exception>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public async Task<JsonNode?> TripJsonAsync(string journeyId, bool polyline = false,
        CancellationToken cancellationToken = default,
        bool scheduledDays = false, bool stopovers = true, bool remarks = true,
        bool subStops = true, bool entrances = true, HafasRequestOptions? requestOptions = null,
        bool linesOfStops = false)
    {
        if (!Profile.SupportsTripDetails)
        {
            throw new NotSupportedException($"Provider '{Profile.ProviderName}' does not support trip details.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(journeyId);

        JsonObject? response = await SendServiceRequestAsync(RequestFormatting.FormatTripRequestJson(journeyId, polyline),
            cancellationToken,
            requestOptions, polyline).ConfigureAwait(false) as JsonObject;

        JsonObject? rawTrip = response?["journey"] as JsonObject;
        JsonArray? tripLocations = response?["common"]?["locL"] as JsonArray;

        if (rawTrip is not null)
        {
            ResolveDetailedLocationReferences(rawTrip, tripLocations, subStops, entrances, linesOfStops);
        }

        JsonObject? trip = rawTrip is null
            ? null
            : TripParser.ParseJson(rawTrip, LuxonTimezones.For(Profile),
                tripLocations, scheduledDays, response?["fpB"]?.ToString(), response?["fpE"]?.ToString(), stopovers, remarks);

        if (trip is not null && Profile.ProviderName == "bvg")
        {
            Parsing.ApplyTripHooks(trip);
        }

        return new JsonObject {["trip"] = trip, ["realtimeDataUpdatedAt"] = Timestamp(response?["planrtTS"])};
    }

    /// <summary>Returns the built-in <c>TripsResult</c> model for this operation.</summary>
    public async Task<TripsResult?> TripsByNameAsync(string lineNameOrTripNumber = "*", bool onlyCurrentlyRunning = true,
        CancellationToken cancellationToken = default, IReadOnlyDictionary<string, bool>? products = null,
        bool scheduledDays = false, DateTimeOffset? when = null, DateTimeOffset? fromWhen = null,
        DateTimeOffset? untilWhen = null, string? currentlyStoppingAt = null, string? lineName = null,
        IReadOnlyList<string>? operatorNames = null, JsonArray? additionalFilters = null,
        HafasRequestOptions? requestOptions = null, bool linesOfStops = false, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result =
            await TripsByNameJsonAsync(lineNameOrTripNumber, onlyCurrentlyRunning, cancellationToken, products, scheduledDays,
                when, fromWhen, untilWhen, currentlyStoppingAt, lineName, operatorNames, additionalFilters, requestOptions,
                linesOfStops).ConfigureAwait(false);

        return result?.Deserialize<TripsResult>(StructResult.Options);
    }

    /// <summary>Searches for trips by line name or trip number.</summary>
    /// <param name="lineNameOrTripNumber">The line name or trip number to match, or <c>*</c> for any trip.</param>
    /// <param name="onlyCurrentlyRunning">Whether to restrict results to trips that are currently running.</param>
    /// <param name="cancellationToken">A token that cancels the operation.</param>
    /// <param name="products">Product overrides keyed by product ID. Omitted entries use the profile defaults.</param>
    /// <param name="scheduledDays">Whether to include scheduled service dates.</param>
    /// <param name="when">An optional reference time for the trip search.</param>
    /// <param name="fromWhen">The optional start of the search window.</param>
    /// <param name="untilWhen">The optional end of the search window.</param>
    /// <param name="currentlyStoppingAt">An optional stop ID to filter by.</param>
    /// <param name="lineName">An optional line name to filter by.</param>
    /// <param name="operatorNames">An optional nonempty list of operator names to filter by.</param>
    /// <param name="additionalFilters">Additional mgate journey filter objects.</param>
    /// <param name="requestOptions">Overrides and transformation hooks for this request.</param>
    /// <param name="linesOfStops">Whether to include lines serving parsed stops.</param>
    /// <returns>A task whose result is an object containing <c>trips</c> and <c>realtimeDataUpdatedAt</c>.</returns>
    /// <exception cref="HafasException">The HAFAS service reported an error or returned an unsupported response.</exception>
    /// <exception cref="HttpRequestException">The HTTP request failed.</exception>
    /// <exception cref="OperationCanceledException">The operation was cancelled.</exception>
    public async Task<JsonNode?> TripsByNameJsonAsync(string lineNameOrTripNumber = "*", bool onlyCurrentlyRunning = true,
        CancellationToken cancellationToken = default, IReadOnlyDictionary<string, bool>? products = null,
        bool scheduledDays = false, DateTimeOffset? when = null, DateTimeOffset? fromWhen = null,
        DateTimeOffset? untilWhen = null, string? currentlyStoppingAt = null, string? lineName = null,
        IReadOnlyList<string>? operatorNames = null, JsonArray? additionalFilters = null,
        HafasRequestOptions? requestOptions = null, bool linesOfStops = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(lineNameOrTripNumber);

        if (currentlyStoppingAt is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(currentlyStoppingAt);
        }

        if (lineName is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(lineName);
        }

        if (operatorNames is not null && (operatorNames.Count == 0 || operatorNames.Any(string.IsNullOrWhiteSpace)))
        {
            throw new ArgumentException("Operator names must be a non-empty collection of non-empty strings.",
                nameof(operatorNames));
        }

        JsonObject? response = await SendServiceRequestAsync(RequestFormatting.FormatJourneyMatchRequestJson(lineNameOrTripNumber,
                onlyCurrentlyRunning, DefaultProductFilter(products), when, fromWhen, untilWhen,
                currentlyStoppingAt, lineName, operatorNames, additionalFilters, LuxonTimezones.For(Profile)), cancellationToken,
            requestOptions).ConfigureAwait(false) as JsonObject;

        JsonArray trips = [];

        if (response?["jnyL"] is JsonArray rawTrips)
        {
            foreach (JsonObject rawTrip in rawTrips.OfType<JsonObject>())
            {
                JsonArray? locationTable = response["common"]?["locL"] as JsonArray;
                ResolveDetailedLocationReferences(rawTrip, locationTable, false, false, linesOfStops);

                JsonObject trip = TripParser.ParseJson(rawTrip, LuxonTimezones.For(Profile), locationTable, scheduledDays,
                    response["fpB"]?.ToString(), response["fpE"]?.ToString());

                if (Profile.ProviderName == "bvg")
                {
                    Parsing.ApplyTripHooks(trip);
                }

                trips.Add(trip);
            }
        }

        return new JsonObject {["trips"] = trips, ["realtimeDataUpdatedAt"] = Timestamp(response?["planrtTS"])};
    }

    private static void AddLocationIds(JsonObject location, JsonObject raw)
    {
        JsonObject ids = [];

        if (raw["globalIdL"] is JsonArray globalIds)
        {
            string? ifopt = globalIds.OfType<JsonObject>().FirstOrDefault(id => id["type"]?.ToString() == "A")?["id"]?.ToString();

            if (!string.IsNullOrWhiteSpace(ifopt))
            {
                ids["ifopt"] = ifopt;
            }
        }
        else if (raw["gidL"] is JsonArray globalIdStrings)
        {
            string? ifopt = globalIdStrings.Select(value => value?.ToString())
                .FirstOrDefault(value => value?.StartsWith("A×", StringComparison.Ordinal) == true);

            if (ifopt is not null)
            {
                ids["ifopt"] = ifopt[2..];
            }
        }

        if (ids.Count > 0)
        {
            location["ids"] = ids;
        }
    }

    private static HttpClient CreateHttpClient(HafasProfile profile)
    {
        HttpClientHandler handler = new()
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli
        };

        if (!string.Equals(profile.ProviderName, "kvb", StringComparison.OrdinalIgnoreCase))
        {
            return new(handler, true);
        }

        X509Certificate2 rootCertificate = KvbRootCertificate.Value;
        X509Certificate2 intermediateCertificate = KvbIntermediateCertificate.Value;

        handler.ServerCertificateCustomValidationCallback = (_, certificate, _, errors) =>
        {
            if (errors == SslPolicyErrors.None)
            {
                return true;
            }

            if (certificate is null ||
                (errors & (SslPolicyErrors.RemoteCertificateNameMismatch | SslPolicyErrors.RemoteCertificateNotAvailable)) != 0)
            {
                return false;
            }

            using X509Chain chain = new();
            chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
            chain.ChainPolicy.CustomTrustStore.Add(rootCertificate);
            chain.ChainPolicy.ExtraStore.Add(intermediateCertificate);
            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;

            return chain.Build(certificate);
        };

        return new(handler, true);
    }

    private static int FindStopover(JsonArray stopovers, string? locationId)
    {
        if (string.IsNullOrEmpty(locationId))
        {
            return -1;
        }

        for (int index = 0; index < stopovers.Count; index++)
        {
            if (stopovers[index]?["stop"] is not JsonObject stop)
            {
                continue;
            }

            if (stop["id"]?.ToString() == locationId || stop["station"]?["id"]?.ToString() == locationId)
            {
                return index;
            }
        }

        return -1;
    }

    private static int? Integer(JsonNode? value)
    {
        return int.TryParse(value?.ToString(), out int number) ? number : null;
    }

    private static X509Certificate2 LoadEmbeddedCertificate(string resourceName)
    {
        using Stream stream = typeof(HafasClient).Assembly.GetManifestResourceStream(resourceName)
                              ?? throw new InvalidOperationException($"Embedded certificate '{resourceName}' was not found.");

        using StreamReader reader = new(stream);

        return X509Certificate2.CreateFromPem(reader.ReadToEnd());
    }

    private static string? LocationId(JsonObject location)
    {
        return location["id"]?.ToString();
    }

    private static DateTimeOffset ParseBoardTime(JsonNode? value)
    {
        return DateTimeOffset.TryParse(value?.ToString(), CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind, out DateTimeOffset parsed)
            ? parsed
            : DateTimeOffset.UnixEpoch;
    }

    private static string RandomizeUserAgent(string userAgent)
    {
        Random random = Random.Shared;
        StringBuilder result = new(userAgent);

        for (int index = random.Next(5, 11); index < result.Length; index += random.Next(5, 11))
        {
            result.Insert(index, UserAgentRandomizationId);
            index += UserAgentRandomizationId.Length;
        }

        return result.ToString();
    }

    private static void SliceJourneyFromTrip(JsonObject journey, string tripId, string previousStopId)
    {
        if (journey["legs"] is not JsonArray legs)
        {
            return;
        }

        JsonObject? leg = legs.OfType<JsonObject>().FirstOrDefault(candidate => candidate["tripId"]?.ToString() == tripId);

        if (leg is null || leg["stopovers"] is not JsonArray stopovers || stopovers.Count == 0 ||
            leg["destination"] is not JsonObject destination)
        {
            return;
        }

        int fromIndex = FindStopover(stopovers, previousStopId);
        int toIndex = FindStopover(stopovers, LocationId(destination));

        if (fromIndex < 0 || toIndex < fromIndex)
        {
            return;
        }

        if (fromIndex == 0 && toIndex == stopovers.Count - 1)
        {
            return;
        }

        JsonObject? from = stopovers[fromIndex] as JsonObject;
        JsonObject? to = stopovers[toIndex] as JsonObject;

        if (from is null || to is null)
        {
            return;
        }

        JsonArray slicedStopovers = [];

        for (int index = fromIndex; index <= toIndex; index++)
        {
            slicedStopovers.Add(stopovers[index]?.DeepClone());
        }

        JsonObject slicedLeg = (JsonObject)leg.DeepClone();
        slicedLeg["stopovers"] = slicedStopovers;
        slicedLeg["origin"] = from["stop"]?.DeepClone();
        slicedLeg["departure"] = from["departure"]?.DeepClone();
        slicedLeg["plannedDeparture"] = from["plannedDeparture"]?.DeepClone();
        slicedLeg["departureDelay"] = from["departureDelay"]?.DeepClone();
        slicedLeg["departurePlatform"] = from["departurePlatform"]?.DeepClone();
        slicedLeg["plannedDeparturePlatform"] = from["plannedDeparturePlatform"]?.DeepClone();
        slicedLeg["destination"] = to["stop"]?.DeepClone();
        slicedLeg["arrival"] = to["arrival"]?.DeepClone();
        slicedLeg["plannedArrival"] = to["plannedArrival"]?.DeepClone();
        slicedLeg["arrivalDelay"] = to["arrivalDelay"]?.DeepClone();
        slicedLeg["arrivalPlatform"] = to["arrivalPlatform"]?.DeepClone();
        slicedLeg["plannedArrivalPlatform"] = to["plannedArrivalPlatform"]?.DeepClone();

        for (int index = 0; index < legs.Count; index++)
        {
            if (ReferenceEquals(legs[index], leg))
            {
                legs[index] = slicedLeg;

                break;
            }
        }
    }

    private static long? Timestamp(JsonNode? value)
    {
        return long.TryParse(value?.ToString(), out long timestamp) && timestamp != 0 ? timestamp : null;
    }

    private static bool TryCoordinate(JsonNode? value, out double coordinate)
    {
        return double.TryParse(value?.ToString(), NumberStyles.Float,
            CultureInfo.InvariantCulture, out coordinate);
    }

    private static void ValidateBounds(double north, double west, double south, double east)
    {
        if (north is < -90 or > 90)
        {
            throw new ArgumentOutOfRangeException(nameof(north));
        }

        if (south is < -90 or > 90)
        {
            throw new ArgumentOutOfRangeException(nameof(south));
        }

        if (west is < -180 or > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(west));
        }

        if (east is < -180 or > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(east));
        }

        if (north == south)
        {
            throw new ArgumentException("Bounding box north and south must differ.");
        }

        if (east == west)
        {
            throw new ArgumentException("Bounding box east and west must differ.");
        }
    }

    private Uri BuildRequestUri(string body, Uri? endpoint = null)
    {
        endpoint ??= Profile.Endpoint;

        if (!Profile.AddChecksum && !Profile.AddMicMac)
        {
            return endpoint;
        }

        if (Profile.Salt is null)
        {
            throw new InvalidOperationException("This profile requires a salt for request authentication.");
        }

        byte[] salt = Profile.SaltIsHex ? Convert.FromHexString(Profile.Salt) : Encoding.UTF8.GetBytes(Profile.Salt);
        byte[] bodyBytes = Encoding.UTF8.GetBytes(body);
        List<string> query = [];

        if (!string.IsNullOrEmpty(endpoint.Query))
        {
            query.Add(endpoint.Query.TrimStart('?'));
        }

        if (Profile.AddChecksum)
        {
            byte[] input = new byte[bodyBytes.Length + salt.Length];
            bodyBytes.CopyTo(input, 0);
            salt.CopyTo(input, bodyBytes.Length);
            query.Add("checksum=" + Uri.EscapeDataString(Convert.ToHexStringLower(MD5.HashData(input))));
        }

        if (Profile.AddMicMac)
        {
            string mic = Convert.ToHexStringLower(MD5.HashData(bodyBytes));
            byte[] micBytes = Encoding.UTF8.GetBytes(mic);
            byte[] input = new byte[micBytes.Length + salt.Length];
            micBytes.CopyTo(input, 0);
            salt.CopyTo(input, micBytes.Length);
            query.Add("mic=" + Uri.EscapeDataString(mic));
            query.Add("mac=" + Uri.EscapeDataString(Convert.ToHexStringLower(MD5.HashData(input))));
        }

        UriBuilder builder = new(endpoint) {Query = string.Join("&", query)};

        return builder.Uri;
    }

    private JsonArray DefaultProductFilter(IReadOnlyDictionary<string, bool>? selection = null)
    {
        return Profile.Products.Length == 0
            ? []
            : new JsonArray(RequestFormatting.FormatProductsFilterJson(Profile, selection));
    }

    private JsonObject FormatJourneyLocation(JsonObject location, string parameterName)
    {
        string? type = location["type"]?.ToString();

        if (type is "station" or "stop")
        {
            string? stationId = location["id"]?.ToString();
            ArgumentException.ThrowIfNullOrWhiteSpace(stationId, parameterName);
            ValidateStationId(stationId, parameterName);
        }

        return Location.FormatJson(location);
    }

    private string GetRequestUserAgent()
    {
        if (!Profile.RandomizeUserAgent)
        {
            return UserAgent;
        }

        if (Profile.ProviderName == "pkp")
        {
            string[] devices =
            [
                "Linux; U; Android 15; 2210132C Build/AQ3A.240912.001",
                "Linux; U; Android 14; 23116PN5BC Build/UKQ1.230804.001",
                "Linux; U; Android 14; moto g 5G - 2024 Build/U1UFNS34.41-98-3-13",
                "Linux; U; Android 13; V2238A Build/UP1A.231005.007", "Linux; U; Android 15; 23090RA98C Build/UP1A.231005.007"
            ];

            return $"Dalvik/2.1.0 ({devices[Random.Shared.Next(devices.Length)]})";
        }

        return RandomizeUserAgent(UserAgent);
    }

    private string GetStationId(JsonObject station)
    {
        ArgumentNullException.ThrowIfNull(station);

        if (station["type"]?.ToString() is not ("station" or "stop"))
        {
            throw new ArgumentException("The location must be a station or stop.", nameof(station));
        }

        string? stationId = station["id"]?.ToString();
        ArgumentException.ThrowIfNullOrWhiteSpace(stationId, nameof(station));
        ValidateStationId(stationId, nameof(station));

        return stationId;
    }

    private async Task<JsonNode?> JourneysCoreAsync(JsonObject fromLocation, JsonObject toLocation, DateTimeOffset? departure,
        bool arriveBy, int transfers, int transferTimeMinutes, int? results, bool stopovers, bool polylines,
        string? contextToken, CancellationToken cancellationToken, JourneyOptions? dbOptions,
        bool remarks, IReadOnlyDictionary<string, bool>? products, string walkingSpeed, string? accessibility,
        bool scheduledDays, bool bike, JsonObject? viaLocation, bool startWithWalking, bool tickets,
        bool subStops, bool entrances, HafasRequestOptions? requestOptions, bool linesOfStops)
    {
        if (arriveBy && !Profile.JourneysOutFrwd)
        {
            throw new NotSupportedException($"Provider '{Profile.ProviderName}' does not support arrival-time journey searches.");
        }

        if (transfers < -1)
        {
            throw new ArgumentOutOfRangeException(nameof(transfers));
        }

        if (transferTimeMinutes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(transferTimeMinutes));
        }

        if (contextToken is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(contextToken);

            if (departure.HasValue || arriveBy)
            {
                throw new ArgumentException("A context token cannot be combined with a departure time or arrive-by search.",
                    nameof(contextToken));
            }
        }

        if (walkingSpeed is not ("slow" or "normal" or "fast"))
        {
            throw new ArgumentException("Walking speed must be slow, normal, or fast.", nameof(walkingSpeed));
        }

        JsonArray journeyFilters = DefaultProductFilter(products);
        JsonObject? accessibilityFilter = Filters.AccessibilityJson(accessibility ?? "");

        if (accessibilityFilter is not null)
        {
            journeyFilters.Add(accessibilityFilter);
        }

        if (bike)
        {
            journeyFilters.Add(Filters.Bike);
        }

        JsonObject request = RequestFormatting.FormatTripSearchRequestJson(fromLocation, toLocation,
            departure ?? DateTimeOffset.Now,
            arriveBy, transfers, transferTimeMinutes, results, contextToken, stopovers, polylines,
            journeyFilters, Profile.JourneysOutFrwd, Profile.JourneysWalkingSpeed ? walkingSpeed : null,
            viaLocation, startWithWalking, tickets || dbOptions?.Tickets == true, LuxonTimezones.For(Profile));

        if (dbOptions is not null && !Profile.IsDbProfile)
        {
            throw new InvalidOperationException("DB journey options require the DB provider profile.");
        }

        if (Profile.IsDbProfile)
        {
            dbOptions ??= new();

            if (tickets)
            {
                dbOptions = dbOptions with {Tickets = true};
            }

            JourneyRequestFormatting.Apply(request, dbOptions);
        }

        JsonObject? response =
            await SendServiceRequestAsync(request, cancellationToken, requestOptions, polylines)
                .ConfigureAwait(false) as JsonObject;

        if (response?["outConL"] is not JsonArray connections)
        {
            return new JsonArray();
        }

        JsonArray? locations = response?["common"]?["locL"] as JsonArray;
        JsonArray journeys = [];

        foreach (JsonObject connection in connections.OfType<JsonObject>())
        {
            journeys.Add(ParseJourneyResult(connection, locations, stopovers, remarks, dbOptions?.FirstClass == true,
                response?["common"]?["tcocL"] as JsonArray, response?["fpB"]?.ToString(), response?["fpE"]?.ToString(),
                scheduledDays, dbOptions, subStops, entrances, linesOfStops, requestOptions?.Language));
        }

        return new JsonObject
        {
            ["earlierRef"] = response?["outCtxScrB"]?.DeepClone(),
            ["laterRef"] = response?["outCtxScrF"]?.DeepClone(),
            ["journeys"] = journeys,
            ["realtimeDataUpdatedAt"] = Timestamp(response?["planrtTS"])
        };
    }

    private JsonObject ParseJourneyResult(JsonObject raw, JsonArray? locations, bool stopovers, bool remarks,
        bool firstClass, JsonArray? loadFactors, string? timetableStart, string? timetableEnd, bool scheduledDays = false,
        JourneyOptions? dbOptions = null, bool subStops = true, bool entrances = true,
        bool linesOfStops = false, string? language = null)
    {
        ResolveDetailedLocationReferences(raw, locations, subStops, entrances, linesOfStops);

        JsonObject parsed = Journey.ParseJson(raw, LuxonTimezones.For(Profile), locations, stopovers,
            Profile.IsDbProfile, firstClass, loadFactors, remarks, timetableStart, timetableEnd, scheduledDays);

        if (Profile.IsDbProfile && dbOptions is not null)
        {
            JourneyParsing.AddOfferSelectionUrls(parsed, dbOptions, language);
        }

        if (Profile.ProviderName == "bvg")
        {
            Parsing.ApplyJourneyHooks(parsed);
        }

        if (Profile.ProviderName == "vbb")
        {
            P.Vbb.JourneyParsing.AddTickets(parsed, raw);
        }

        if (Profile.ProviderName == "nahsh")
        {
            P.Nahsh.JourneyParsing.AddTickets(parsed, raw);
        }

        return parsed;
    }

    private JsonObject? ParseLocation(JsonObject raw, JsonArray? commonLocations = null,
        bool includeSubStops = true, bool includeEntrances = true, bool includeLinesOfStops = false, int depth = 4,
        HashSet<JsonObject>? ancestors = null)
    {
        ancestors ??= new(ReferenceEqualityComparer.Instance);

        if (!ancestors.Add(raw))
        {
            return null;
        }

        JsonObject parsed = LocationParser.ParseJson(raw, Profile);

        if (Profile.IsDbProfile)
        {
            LocationParsing.AddDetails(parsed, raw);
        }

        if (Profile.ProviderName is "bvg" or "vbb")
        {
            ParseLocDhid.ParseAndAddLocationDhid(parsed, raw);
        }

        if (Profile.ProviderName == "pkp")
        {
            P.Pkp.Parsing.FixLocation(parsed);
        }

        if (Profile.ProviderName == "oebb")
        {
            parsed = P.Oebb.Parsing.FixWeirdPoiJson(parsed);
        }

        if (raw["type"]?.ToString() != "S" || parsed["type"]?.ToString() is not ("station" or "stop"))
        {
            ancestors.Remove(raw);

            return parsed;
        }

        if (commonLocations is not null && raw["stopLocL"] is JsonArray availableStopIndexes)
        {
            int? masterIndex = Integer(raw["mMastLocX"]);

            bool hasSubStops = availableStopIndexes.Any(indexNode => int.TryParse(indexNode?.ToString(), out int index) &&
                                                                     index != masterIndex && index >= 0 &&
                                                                     index < commonLocations.Count &&
                                                                     commonLocations[index] is JsonObject);

            parsed["type"] = raw["isMainMast"]?.ToString() is "1" or "true" || hasSubStops ? "station" : "stop";
        }

        if (raw.ContainsKey("meta"))
        {
            parsed["isMeta"] = JsonTruthiness.IsTruthy(raw["meta"]);
        }

        AddLocationIds(parsed, raw);

        if (includeSubStops && depth > 0 && raw["stopLocL"] is JsonArray stopIndexes && commonLocations is not null)
        {
            JsonArray stops = [];
            int? masterIndex = Integer(raw["mMastLocX"]);

            foreach (JsonNode? stopIndexNode in stopIndexes)
            {
                if (!int.TryParse(stopIndexNode?.ToString(), out int stopIndex) || stopIndex == masterIndex ||
                    stopIndex < 0 || stopIndex >= commonLocations.Count || commonLocations[stopIndex] is not JsonObject stopRaw)
                {
                    continue;
                }

                if (ParseLocation(stopRaw, commonLocations, true, includeEntrances,
                        includeLinesOfStops, depth - 1, ancestors) is { } parsedStop)
                {
                    stops.Add(parsedStop);
                }
            }

            if (stops.Count > 0)
            {
                parsed["type"] = "station";
                parsed["stops"] = stops;
            }
        }

        if (raw["mMastLocX"] is JsonNode masterNode && Integer(masterNode) is { } masterIndexValue &&
            commonLocations is not null && masterIndexValue >= 0 && masterIndexValue < commonLocations.Count &&
            commonLocations[masterIndexValue] is JsonObject masterRaw && depth > 0)
        {
            if (ParseLocation(masterRaw, commonLocations, false, false,
                    includeLinesOfStops, depth - 1, ancestors) is { } master)
            {
                master["type"] = "station";
                parsed["station"] = master;
            }
        }

        if (includeEntrances && raw["entryLocL"] is JsonArray entranceIndexes && commonLocations is not null)
        {
            JsonArray parsedEntrances = [];

            foreach (JsonNode? entranceIndexNode in entranceIndexes)
            {
                if (!int.TryParse(entranceIndexNode?.ToString(), out int entranceIndex) || entranceIndex < 0 ||
                    entranceIndex >= commonLocations.Count || commonLocations[entranceIndex] is not JsonObject entranceRaw)
                {
                    continue;
                }

                JsonObject? entrance = ParseLocation(entranceRaw, commonLocations, false, false,
                    includeLinesOfStops, depth - 1, ancestors);

                if (entrance?["location"] is JsonObject coordinates)
                {
                    parsedEntrances.Add(coordinates.DeepClone());
                }
            }

            if (parsedEntrances.Count > 0)
            {
                parsed["entrances"] = parsedEntrances;
            }
        }

        if (includeLinesOfStops && raw["lines"] is JsonArray lines)
        {
            parsed["lines"] = lines.DeepClone();
        }

        if (Profile.ProviderName == "nahsh")
        {
            P.Nahsh.Parsing.FixLocation(parsed);
        }

        LocationHints.AddTo(parsed, raw);
        ancestors.Remove(raw);

        return parsed;
    }

    private JsonArray ParseLocations(JsonArray? locations, JsonArray? commonLocations = null,
        bool subStops = true, bool entrances = true, bool linesOfStops = false)
    {
        JsonArray result = [];

        if (locations is null)
        {
            return result;
        }

        foreach (JsonObject location in locations.OfType<JsonObject>())
        {
            result.Add(ParseLocation(location, commonLocations, subStops, entrances, linesOfStops));
        }

        return result;
    }

    private async Task<JsonNode?> ReachableFromCoreAsync(JsonObject location, DateTimeOffset? when,
        int? maxDurationMinutes, int maxTransfers, CancellationToken cancellationToken,
        IReadOnlyDictionary<string, bool>? products, bool subStops, bool entrances,
        bool polylines, HafasRequestOptions? requestOptions, bool linesOfStops)
    {
        TimeZoneInfo timeZone = LuxonTimezones.For(Profile);

        JsonObject? response = await SendServiceRequestAsync(RequestFormatting.FormatReachableFromRequestJson(location,
                when ?? DateTimeOffset.Now,
                maxDurationMinutes, maxTransfers, timeZone, DefaultProductFilter(products)), cancellationToken,
            requestOptions, polylines).ConfigureAwait(false) as JsonObject;

        if (response?["posL"] is not JsonArray positions)
        {
            throw new HafasException("Invalid response: expected posL.", shouldRetry: true);
        }

        JsonArray? rawLocations = response["common"]?["locL"] as JsonArray;
        SortedDictionary<int, JsonArray> groups = [];

        foreach (JsonObject position in positions.OfType<JsonObject>()
                     .OrderBy(position => Integer(position["dur"]) ?? int.MaxValue))
        {
            int? duration = Integer(position["dur"]);
            int? locationIndex = Integer(position["locX"]);

            if (!duration.HasValue || !locationIndex.HasValue || rawLocations is null || locationIndex < 0 ||
                locationIndex >= rawLocations.Count || rawLocations[locationIndex.Value] is not JsonObject rawLocation)
            {
                continue;
            }

            if (!groups.TryGetValue(duration.Value, out JsonArray? stations))
            {
                groups[duration.Value] = stations = [];
            }

            stations.Add(ParseLocation(rawLocation, rawLocations, subStops, entrances, linesOfStops));
        }

        JsonArray reachable = [];

        foreach ((int duration, JsonArray stations) in groups)
        {
            reachable.Add(new JsonObject {["duration"] = duration, ["stations"] = stations});
        }

        return new JsonObject {["reachable"] = reachable, ["realtimeDataUpdatedAt"] = Timestamp(response["planrtTS"])};
    }

    private void ResolveDetailedLocationLists(JsonObject parent, JsonArray? locations, bool subStops,
        bool entrances, bool linesOfStops)
    {
        if (locations is null)
        {
            return;
        }

        foreach ((string indexKey, string locationKey) in new[] {("fLocX", "fromLocations"), ("tLocX", "toLocations")})
        {
            if (parent[indexKey] is not JsonArray indexes)
            {
                continue;
            }

            JsonArray parsed = [];

            foreach (JsonNode? indexNode in indexes)
            {
                if (int.TryParse(indexNode?.ToString(), out int index) && index >= 0 && index < locations.Count &&
                    locations[index] is JsonObject rawLocation)
                {
                    parsed.Add(ParseLocation(rawLocation, locations, subStops, entrances, linesOfStops));
                }
                else
                {
                    parsed.Add(null);
                }
            }

            parent[locationKey] = parsed;
        }
    }

    private void ResolveDetailedLocationReferences(JsonNode? node, JsonArray? locations,
        bool subStops = true, bool entrances = true, bool linesOfStops = false)
    {
        if (node is JsonObject current)
        {
            if (locations is not null && int.TryParse(current["locX"]?.ToString(), out int index) &&
                index >= 0 && index < locations.Count && locations[index] is JsonObject rawLocation)
            {
                current["location"] = ParseLocation(rawLocation, locations, subStops, entrances, linesOfStops);
            }

            ResolveDetailedLocationLists(current, locations, subStops, entrances, linesOfStops);

            foreach (KeyValuePair<string, JsonNode?> child in current.ToArray())
            {
                ResolveDetailedLocationReferences(child.Value, locations, subStops, entrances, linesOfStops);
            }
        }
        else if (node is JsonArray array)
        {
            foreach (JsonNode? child in array)
            {
                ResolveDetailedLocationReferences(child, locations, subStops, entrances, linesOfStops);
            }
        }
    }

    private void ResolveProductLocation(JsonObject product, string indexName, string targetName, JsonArray? locations,
        bool subStops = true, bool entrances = true, bool linesOfStops = false)
    {
        if (!int.TryParse(product[indexName]?.ToString(), out int index) ||
            locations is null || index < 0 || index >= locations.Count || locations[index] is not JsonObject location)
        {
            return;
        }

        product[targetName] = ParseLocation(location, locations, subStops, entrances, linesOfStops);
    }

    private void ResolveStationBoardReferences(JsonObject response, JsonObject item,
        bool subStops = true, bool entrances = true, bool linesOfStops = false)
    {
        JsonObject? common = response["common"] as JsonObject;
        JsonArray? locations = common?["locL"] as JsonArray;
        JsonArray? products = common?["prodL"] as JsonArray;

        if (locations is not null)
        {
            ResolveDetailedLocationReferences(item, locations, subStops, entrances, linesOfStops);
        }

        if (item["line"] is null && item["prodX"] is JsonValue lineIndexValue &&
            lineIndexValue.TryGetValue(out int lineIndex) &&
            products is not null && lineIndex >= 0 && lineIndex < products.Count && products[lineIndex] is JsonObject rawLine)
        {
            item["line"] = Line.ParseJson(rawLine, Profile);
        }

        if (item["prodL"] is JsonArray productList && productList.OfType<JsonObject>().FirstOrDefault() is { } primaryProduct &&
            locations is not null)
        {
            ResolveProductLocation(primaryProduct, "fLocX", "fromLocation", locations, subStops, entrances, linesOfStops);
            ResolveProductLocation(primaryProduct, "tLocX", "toLocation", locations, subStops, entrances, linesOfStops);

            if (primaryProduct["fromLocation"] is JsonObject origin)
            {
                item["origin"] = origin.DeepClone();
            }

            if (primaryProduct["toLocation"] is JsonObject destination)
            {
                item["destination"] = destination.DeepClone();
            }
        }
    }

    private async Task<JsonNode?> SendServiceRequestAsync(JsonObject serviceRequest, CancellationToken cancellationToken,
        HafasRequestOptions? requestOptions = null, bool includePolylines = false)
    {
        requestOptions ??= new();
        string method = serviceRequest["meth"]?.ToString() ?? string.Empty;

        if (Profile.IsDbProfile)
        {
            JsonObject? configuration = serviceRequest["cfg"] as JsonObject;

            if (configuration is null)
            {
                serviceRequest["cfg"] = configuration = [];
            }

            if (requestOptions.RoutingMode is not null)
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(requestOptions.RoutingMode);
                configuration["rtMode"] = requestOptions.RoutingMode;
            }
            else
            {
                configuration["rtMode"] ??= RoutingModes.Realtime;
            }
        }

        HafasRequestContext context = new(Profile, method, requestOptions);

        JsonObject body = new()
        {
            ["lang"] = string.IsNullOrEmpty(requestOptions.Language) ? Profile.Language : requestOptions.Language,
            ["svcReqL"] = new JsonArray(serviceRequest),
            ["client"] = Profile.Client.DeepClone(),
            ["auth"] = Profile.Authentication.DeepClone()
        };

        if (Profile.Extension is not null)
        {
            body["ext"] = Profile.Extension;
        }

        if (Profile.ProtocolVersion is not null)
        {
            body["ver"] = Profile.ProtocolVersion;
        }

        if (Profile.TransformRequestBody is not null)
        {
            body = Profile.TransformRequestBody(context, body)
                   ?? throw new InvalidOperationException("The profile request-body transform returned null.");
        }

        if (requestOptions.TransformRequestBody is not null)
        {
            body = requestOptions.TransformRequestBody(context, body)
                   ?? throw new InvalidOperationException("The request-body transform returned null.");
        }

        string bodyText = body.ToJsonString(_jsonOptions);
        using HttpRequestMessage message = new(HttpMethod.Post, Profile.Endpoint);
        message.Headers.UserAgent.ParseAdd(GetRequestUserAgent());
        message.Headers.Accept.Add(new("application/json"));
        message.Content = new StringContent(bodyText, Encoding.UTF8, "application/json");
        Profile.TransformRequest?.Invoke(context, message);
        requestOptions.TransformRequest?.Invoke(context, message);

        string transformedBody = message.Content is null
            ? string.Empty
            : await message.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        message.RequestUri = BuildRequestUri(transformedBody, message.RequestUri ?? Profile.Endpoint);

        using HttpResponseMessage response = await _httpClient
            .SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        response.EnsureSuccessStatusCode();
        string? contentType = response.Content.Headers.ContentType?.MediaType;

        if (contentType is not null && !string.Equals(contentType, "application/json", StringComparison.OrdinalIgnoreCase))
        {
            throw new HafasException($"Unsupported HAFAS response content type: {contentType}.");
        }

        string text = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        JsonNode root = JsonNode.Parse(text) ?? throw new HafasException("HAFAS returned an empty response.");
        JsonNode? serviceResult = Request.ParseResponseJson(root);

        if (serviceResult is JsonObject resultObject)
        {
            _ = Common.ParseJson(resultObject, Profile, includePolylines);
        }

        return serviceResult;
    }

    private async Task<JsonNode?> StationBoardAsync(string stationId, string type, DateTimeOffset? when, int duration,
        int? results, CancellationToken cancellationToken, bool remarks, string? lineId, string? directionId,
        bool includeRelatedStations, bool stopovers, IReadOnlyDictionary<string, bool>? products,
        bool subStops, bool entrances, bool linesOfStops, HafasRequestOptions? requestOptions, bool firstClass)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stationId);
        ValidateStationId(stationId, nameof(stationId));

        if (!string.IsNullOrWhiteSpace(directionId))
        {
            ValidateStationId(directionId, nameof(directionId));
        }

        if (duration < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(duration));
        }

        TimeZoneInfo timeZone = LuxonTimezones.For(Profile);

        JsonNode? response = await SendServiceRequestAsync(RequestFormatting.FormatStationBoardRequestJson(stationId, type,
                when ?? DateTimeOffset.Now,
                duration, results, DefaultProductFilter(products), timeZone, lineId, directionId, includeRelatedStations,
                Profile.DeparturesGetPasslist, Profile.DeparturesStbFltrEquiv, stopovers), cancellationToken, requestOptions)
            .ConfigureAwait(false);

        JsonArray items = [];

        JsonArray? parsedLocations = response?["common"]?["locL"] is JsonArray locationTable
            ? ParseLocations(locationTable, locationTable, subStops, entrances, linesOfStops)
            : null;

        if (response?["jnyL"] is JsonArray journeys)
        {
            foreach (JsonObject item in journeys.OfType<JsonObject>())
            {
                if (response is JsonObject responseObject)
                {
                    ResolveStationBoardReferences(responseObject, item, subStops, entrances, linesOfStops);
                }

                JsonObject parsedItem = type == "DEP"
                    ? Departure.ParseJson(item, timeZone, remarks, stopovers, parsedLocations, subStops, entrances, linesOfStops)
                    : Arrival.ParseJson(item, timeZone, remarks, stopovers, parsedLocations, subStops, entrances, linesOfStops);

                if (Profile.IsDbProfile && response?["common"]?["tcocL"] is JsonArray loadFactors)
                {
                    string? loadFactor = JourneyParsing.ParseLoadFactor(
                        loadFactors, item["stbStop"]?["dTrnCmpSX"]?["tcocX"] as JsonArray, firstClass);

                    if (loadFactor is not null)
                    {
                        parsedItem["loadFactor"] = loadFactor;
                    }
                }

                if (Profile.ProviderName == "bvg" || (Profile.ProviderName == "vbb" && type == "DEP"))
                {
                    Parsing.RenameRingbahn(parsedItem, type == "DEP");
                }

                if (Profile.ProviderName == "bvg")
                {
                    Parsing.AddStopOccupancy(parsedItem);

                    foreach (JsonObject stopover in (parsedItem["nextStopovers"] as JsonArray ??
                                                     parsedItem["previousStopovers"] as JsonArray ?? []).OfType<JsonObject>())
                    {
                        Parsing.AddStopOccupancy(stopover);
                    }
                }

                items.Add(parsedItem);
            }
        }

        string propertyName = type == "DEP" ? "departures" : "arrivals";
        JsonArray sortedItems = [];

        foreach ((JsonObject Value, int Index, DateTimeOffset When) item in items.OfType<JsonObject>()
                     .Select((value, index) => (Value: value, Index: index, When: ParseBoardTime(value["when"])))
                     .OrderBy(item => item.When)
                     .ThenBy(item => item.Index))
        {
            sortedItems.Add(item.Value.DeepClone());
        }

        return new JsonObject {[propertyName] = sortedItems, ["realtimeDataUpdatedAt"] = Timestamp(response?["planrtTS"])};
    }

    private void ValidateStationId(string stationId, string parameterName)
    {
        if (!Profile.IsDbProfile)
        {
            return;
        }

        if (stationId.Length < 6 || stationId.Any(character => character is < '0' or > '9'))
        {
            throw new ArgumentException("DB station IDs must be IBNR numbers containing at least six digits.", parameterName);
        }
    }
}