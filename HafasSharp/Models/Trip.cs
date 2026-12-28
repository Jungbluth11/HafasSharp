using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS Trip data.</summary>
public readonly record struct Trip : IOccupancy
{
    /// <summary>Gets the Arrival value when supplied by the provider.</summary>
    public string? Arrival { get; init; }

    /// <summary>Gets the ArrivalDelay value when supplied by the provider.</summary>
    public int? ArrivalDelay { get; init; }

    /// <summary>Gets the ArrivalPlatform value when supplied by the provider.</summary>
    public string? ArrivalPlatform { get; init; }

    /// <summary>Gets the Cancelled value when supplied by the provider.</summary>
    public bool? Cancelled { get; init; }

    /// <summary>Gets the Departure value when supplied by the provider.</summary>
    public string? Departure { get; init; }

    /// <summary>Gets the DepartureDelay value when supplied by the provider.</summary>
    public int? DepartureDelay { get; init; }

    /// <summary>Gets the DeparturePlatform value when supplied by the provider.</summary>
    public string? DeparturePlatform { get; init; }

    /// <summary>Gets the Destination value when supplied by the provider.</summary>
    public Stop? Destination { get; init; }

    /// <summary>Gets the Direction value when supplied by the provider.</summary>
    public string? Direction { get; init; }

    /// <summary>Gets the Id value when supplied by the provider.</summary>
    public string? Id { get; init; }

    /// <summary>Gets the Line value when supplied by the provider.</summary>
    public Line? Line { get; init; }

    /// <summary>Gets the Origin value when supplied by the provider.</summary>
    public Stop? Origin { get; init; }

    /// <summary>Gets the PlannedArrival value when supplied by the provider.</summary>
    public string? PlannedArrival { get; init; }

    /// <summary>Gets the PlannedArrivalPlatform value when supplied by the provider.</summary>
    public string? PlannedArrivalPlatform { get; init; }

    /// <summary>Gets the PlannedDeparture value when supplied by the provider.</summary>
    public string? PlannedDeparture { get; init; }

    /// <summary>Gets the PlannedDeparturePlatform value when supplied by the provider.</summary>
    public string? PlannedDeparturePlatform { get; init; }

    /// <summary>Gets the PrognosedArrival value when supplied by the provider.</summary>
    public string? PrognosedArrival { get; init; }

    /// <summary>Gets the PrognosedDeparture value when supplied by the provider.</summary>
    public string? PrognosedDeparture { get; init; }

    /// <summary>Gets the Remarks value when supplied by the provider.</summary>
    public Remark[]? Remarks { get; init; }

    /// <summary>Gets the Stopovers value when supplied by the provider.</summary>
    public Stopover[]? Stopovers { get; init; }

    /// <summary>Gets the Type value when supplied by the provider.</summary>
    public string? Type { get; init; }

    /// <summary>Gets the provider's Occupancy field when available.</summary>
    public string? Occupancy { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}