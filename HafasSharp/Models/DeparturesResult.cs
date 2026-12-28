using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS DeparturesResult data.</summary>
public readonly record struct DeparturesResult : IProviderData
{
    /// <summary>Gets the Departures value when supplied by the provider.</summary>
    public BoardEntry[]? Departures { get; init; }

    /// <summary>Gets the RealtimeDataUpdatedAt value when supplied by the provider.</summary>
    public long? RealtimeDataUpdatedAt { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}