using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS Journey data.</summary>
public readonly record struct Journey : IJourneyFares
{
    /// <summary>Gets the Legs value when supplied by the provider.</summary>
    public Leg[]? Legs { get; init; }

    /// <summary>Gets the RefreshToken value when supplied by the provider.</summary>
    public string? RefreshToken { get; init; }

    /// <summary>Gets the Remarks value when supplied by the provider.</summary>
    public Remark[]? Remarks { get; init; }

    /// <summary>Gets the Type value when supplied by the provider.</summary>
    public string? Type { get; init; }

    /// <summary>Gets the provider's Price field when available.</summary>
    public FarePrice? Price { get; init; }

    /// <summary>Gets the provider's Tickets field when available.</summary>
    public Ticket[]? Tickets { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}