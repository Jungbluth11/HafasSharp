using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS JourneysResult data.</summary>
public readonly record struct JourneysResult : IProviderData
{
    /// <summary>Gets the EarlierRef value when supplied by the provider.</summary>
    public string? EarlierRef { get; init; }

    /// <summary>Gets the Journeys value when supplied by the provider.</summary>
    public Journey[]? Journeys { get; init; }

    /// <summary>Gets the LaterRef value when supplied by the provider.</summary>
    public string? LaterRef { get; init; }

    /// <summary>Gets the RealtimeDataUpdatedAt value when supplied by the provider.</summary>
    public long? RealtimeDataUpdatedAt { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}