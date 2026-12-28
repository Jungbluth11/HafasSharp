using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS CommonData data.</summary>
public readonly record struct CommonData : IProviderData
{
    /// <summary>Gets the provider's Hints field.</summary>
    public Remark?[]? Hints { get; init; }

    /// <summary>Gets the provider's Icons field.</summary>
    public Icon?[]? Icons { get; init; }

    /// <summary>Gets the provider's Lines field.</summary>
    public Line?[]? Lines { get; init; }

    /// <summary>Gets the provider's Locations field.</summary>
    public Stop?[]? Locations { get; init; }

    /// <summary>Gets the provider's Operators field.</summary>
    public Operator?[]? Operators { get; init; }

    /// <summary>Gets the provider's Polylines field.</summary>
    public Polyline?[]? Polylines { get; init; }

    /// <summary>Gets the provider's Warnings field.</summary>
    public Remark?[]? Warnings { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}