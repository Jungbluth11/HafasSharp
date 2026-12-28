using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS ArrivalsResult data.</summary>
public readonly record struct ArrivalsResult : IProviderData
{
    /// <summary>Gets the Arrivals value when supplied by the provider.</summary>
    public BoardEntry[]? Arrivals { get; init; }

    /// <summary>Gets the RealtimeDataUpdatedAt value when supplied by the provider.</summary>
    public long? RealtimeDataUpdatedAt { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}