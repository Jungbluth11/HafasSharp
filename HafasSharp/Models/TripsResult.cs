using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS TripsResult data.</summary>
public readonly record struct TripsResult : IProviderData
{
    /// <summary>Gets the RealtimeDataUpdatedAt value when supplied by the provider.</summary>
    public long? RealtimeDataUpdatedAt { get; init; }

    /// <summary>Gets the Trips value when supplied by the provider.</summary>
    public Trip[]? Trips { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}