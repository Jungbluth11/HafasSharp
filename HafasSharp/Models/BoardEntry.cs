using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS BoardEntry data.</summary>
public readonly record struct BoardEntry : IProviderData
{
    /// <summary>Gets the Cancelled value when supplied by the provider.</summary>
    public bool? Cancelled { get; init; }

    /// <summary>Gets the CurrentTripPosition value when supplied by the provider.</summary>
    public Coordinates? CurrentTripPosition { get; init; }

    /// <summary>Gets the Delay value when supplied by the provider.</summary>
    public int? Delay { get; init; }

    /// <summary>Gets the Destination value when supplied by the provider.</summary>
    public Stop? Destination { get; init; }

    /// <summary>Gets the Direction value when supplied by the provider.</summary>
    public string? Direction { get; init; }

    /// <summary>Gets the Line value when supplied by the provider.</summary>
    public Line? Line { get; init; }

    /// <summary>Gets the Origin value when supplied by the provider.</summary>
    public Stop? Origin { get; init; }

    /// <summary>Gets the PlannedPlatform value when supplied by the provider.</summary>
    public string? PlannedPlatform { get; init; }

    /// <summary>Gets the PlannedWhen value when supplied by the provider.</summary>
    public string? PlannedWhen { get; init; }

    /// <summary>Gets the Platform value when supplied by the provider.</summary>
    public string? Platform { get; init; }

    /// <summary>Gets the PrognosedPlatform value when supplied by the provider.</summary>
    public string? PrognosedPlatform { get; init; }

    /// <summary>Gets the PrognosedWhen value when supplied by the provider.</summary>
    public string? PrognosedWhen { get; init; }

    /// <summary>Gets the PrognosisType value when supplied by the provider.</summary>
    public string? PrognosisType { get; init; }

    /// <summary>Gets the Provenance value when supplied by the provider.</summary>
    public string? Provenance { get; init; }

    /// <summary>Gets the Remarks value when supplied by the provider.</summary>
    public Remark[]? Remarks { get; init; }

    /// <summary>Gets the Stop value when supplied by the provider.</summary>
    public Stop? Stop { get; init; }

    /// <summary>Gets the TripId value when supplied by the provider.</summary>
    public string? TripId { get; init; }

    /// <summary>Gets the Type value when supplied by the provider.</summary>
    public string? Type { get; init; }

    /// <summary>Gets the When value when supplied by the provider.</summary>
    public string? When { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}