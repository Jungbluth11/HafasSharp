using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS ReachableResult data.</summary>
public readonly record struct ReachableResult : IProviderData
{
    /// <summary>Gets the Reachable value when supplied by the provider.</summary>
    public ReachableGroup[]? Reachable { get; init; }

    /// <summary>Gets the RealtimeDataUpdatedAt value when supplied by the provider.</summary>
    public long? RealtimeDataUpdatedAt { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}