using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS Movement data.</summary>
public readonly record struct Movement : IProviderData
{
    /// <summary>Gets the Destination value when supplied by the provider.</summary>
    public Stop? Destination { get; init; }

    /// <summary>Gets the Direction value when supplied by the provider.</summary>
    public string? Direction { get; init; }

    /// <summary>Gets the provider's Frames field when available.</summary>
    public MovementFrame[]? Frames { get; init; }

    /// <summary>Gets the Line value when supplied by the provider.</summary>
    public Line? Line { get; init; }

    /// <summary>Gets the Location value when supplied by the provider.</summary>
    public Coordinates? Location { get; init; }

    /// <summary>Gets the NextStopovers value when supplied by the provider.</summary>
    public Stopover[]? NextStopovers { get; init; }

    /// <summary>Gets the Origin value when supplied by the provider.</summary>
    public Stop? Origin { get; init; }

    /// <summary>Gets the TripId value when supplied by the provider.</summary>
    public string? TripId { get; init; }

    /// <summary>Gets the Type value when supplied by the provider.</summary>
    public string? Type { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}