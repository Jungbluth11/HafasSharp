using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS RemarksResult data.</summary>
public readonly record struct RemarksResult : IProviderData
{
    /// <summary>Gets the RealtimeDataUpdatedAt value when supplied by the provider.</summary>
    public long? RealtimeDataUpdatedAt { get; init; }

    /// <summary>Gets the Remarks value when supplied by the provider.</summary>
    public Remark[]? Remarks { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}