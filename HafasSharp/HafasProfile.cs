using System.Text.Json.Nodes;

namespace HafasSharp;

/// <summary>Connection and protocol settings for one HAFAS deployment.</summary>
public sealed class HafasProfile
{
    /// <summary>Gets whether to append a checksum to signed requests.</summary>
    public bool AddChecksum { get; init; }

    /// <summary>Gets whether to append the mgate MIC and MAC authentication values.</summary>
    public bool AddMicMac { get; init; }

    /// <summary>Gets the authentication object sent as <c>auth</c>.</summary>
    public JsonObject Authentication { get; init; } = new() {["type"] = "AID", ["aid"] = ""};

    /// <summary>Gets the client identification object sent as <c>client</c>.</summary>
    public JsonObject Client { get; init; } =
        new() {["id"] = "HAFAS", ["type"] = "WEB", ["name"] = "hafas-client", ["ver"] = "1.0"};

    /// <summary>Gets whether station board requests can ask for intermediate stops.</summary>
    public bool DeparturesGetPasslist { get; init; }

    /// <summary>Gets whether station board requests can filter equivalent stations.</summary>
    public bool DeparturesStbFltrEquiv { get; init; }

    /// <summary>Gets the absolute HTTP or HTTPS URI of the mgate endpoint.</summary>
    public required Uri Endpoint { get; init; }

    /// <summary>Gets the provider-specific protocol extension, if configured.</summary>
    public string? Extension { get; init; }

    /// <summary>Gets whether to apply DB-specific request and response behavior.</summary>
    public bool IsDbProfile { get; init; }

    /// <summary>Gets whether journey searches can transmit the <c>outFrwd</c> direction flag.</summary>
    public bool JourneysOutFrwd { get; init; } = true;

    /// <summary>Gets whether journey searches can specify a walking speed.</summary>
    public bool JourneysWalkingSpeed { get; init; }

    /// <summary>Gets the default language code sent to the endpoint.</summary>
    public string Language { get; init; } = "en";

    /// <summary>Gets the locale associated with the provider.</summary>
    public string Locale { get; init; } = "en";

    /// <summary>Gets the transport products and class bitmasks supported by the provider.</summary>
    public HafasProduct[] Products { get; init; } = Array.Empty<HafasProduct>();

    /// <summary>Gets the mgate protocol version sent to the endpoint, if configured.</summary>
    public string? ProtocolVersion { get; init; }

    /// <summary>Gets the profile identifier, if configured.</summary>
    public string? ProviderName { get; init; }

    /// <summary>Gets whether requests use a randomized HTTP user agent.</summary>
    public bool RandomizeUserAgent { get; init; }

    /// <summary>Gets whether to send refresh tokens in <c>outReconL</c> instead of <c>ctxRecon</c>.</summary>
    public bool RefreshJourneyUseOutReconL { get; init; }

    /// <summary>Gets whether remarks searches can request route geometry.</summary>
    public bool RemarksGetPolyline { get; init; } = true;

    /// <summary>Gets the salt used for checksum or MIC/MAC authentication.</summary>
    public string? Salt { get; init; }

    /// <summary>Gets whether the salt is supplied as hexadecimal bytes.</summary>
    public bool SaltIsHex { get; init; }

    /// <summary>Gets whether the provider supports searching from an existing trip.</summary>
    public bool SupportsJourneysFromTrip { get; init; }

    /// <summary>Gets whether the provider supports line search.</summary>
    public bool SupportsLines { get; init; } = true;

    /// <summary>Gets whether the provider supports geographic queries for vehicle positions.</summary>
    public bool SupportsRadar { get; init; }

    /// <summary>Gets whether the provider supports searches for reachable stops.</summary>
    public bool SupportsReachableFrom { get; init; }

    /// <summary>Gets whether the provider supports reconstructing a journey from a refresh token.</summary>
    public bool SupportsRefreshJourney { get; init; } = true;

    /// <summary>Gets whether the provider supports searching for service notices.</summary>
    public bool SupportsRemarks { get; init; } = true;

    /// <summary>Gets whether the provider supports detailed vehicle trip queries.</summary>
    public bool SupportsTripDetails { get; init; }

    /// <summary>Gets the system time zone ID used for timetable values.</summary>
    public string TimeZoneId { get; init; } = "UTC";

    /// <summary>Mutates each HTTP request after its default headers and body are set.</summary>
    public Action<HafasRequestContext, HttpRequestMessage>? TransformRequest { get; init; }

    /// <summary>Transforms each mgate request body after the default envelope is created.</summary>
    public Func<HafasRequestContext, JsonObject, JsonObject>? TransformRequestBody { get; init; }
}

/// <summary>Defines a provider's transport product and its protocol class masks.</summary>
/// <param name="Id">The identifier used in product filters.</param>
/// <param name="Bitmasks">The positive mgate class masks mapped to this product.</param>
/// <param name="IsDefault">Whether requests include this product by default.</param>
/// <param name="Mode">The transport mode, if provided.</param>
/// <param name="Name">The display name, if provided.</param>
/// <param name="ShortName">The abbreviated display name, if provided.</param>
public sealed record HafasProduct(
    string Id,
    IReadOnlyList<int> Bitmasks,
    bool IsDefault,
    string? Mode = null,
    string? Name = null,
    string? ShortName = null);