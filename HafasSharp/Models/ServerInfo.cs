using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS ServerInfo data.</summary>
public readonly record struct ServerInfo : IProviderData
{
    /// <summary>Gets the HciVersion value when supplied by the provider.</summary>
    public string? HciVersion { get; init; }

    /// <summary>Gets the RealtimeDataUpdatedAt value when supplied by the provider.</summary>
    public long? RealtimeDataUpdatedAt { get; init; }

    /// <summary>Gets the ServerTime value when supplied by the provider.</summary>
    public string? ServerTime { get; init; }

    /// <summary>Gets the TimetableEnd value when supplied by the provider.</summary>
    public string? TimetableEnd { get; init; }

    /// <summary>Gets the TimetableStart value when supplied by the provider.</summary>
    public string? TimetableStart { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}