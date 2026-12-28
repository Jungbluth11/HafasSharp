using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS PointGeometry data.</summary>
public readonly record struct PointGeometry : IProviderData
{
    /// <summary>Gets the provider's Coordinates field.</summary>
    public double[]? Coordinates { get; init; }

    /// <summary>Gets the provider's Type field.</summary>
    public string? Type { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}