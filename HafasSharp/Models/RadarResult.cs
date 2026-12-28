using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS RadarResult data.</summary>
public readonly record struct RadarResult : IProviderData
{
    /// <summary>Gets the Movements value when supplied by the provider.</summary>
    public Movement[]? Movements { get; init; }

    /// <summary>Gets the RealtimeDataUpdatedAt value when supplied by the provider.</summary>
    public long? RealtimeDataUpdatedAt { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}