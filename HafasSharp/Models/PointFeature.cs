using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS PointFeature data.</summary>
public readonly record struct PointFeature : IProviderData
{
    /// <summary>Gets the provider's Geometry field.</summary>
    public PointGeometry? Geometry { get; init; }

    /// <summary>Gets the provider's Properties field.</summary>
    public Stop? Properties { get; init; }

    /// <summary>Gets the provider's Type field.</summary>
    public string? Type { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}