using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS BoundingRectangle data.</summary>
public readonly record struct BoundingRectangle : IProviderData
{
    /// <summary>Gets the provider's LlCrd field.</summary>
    public GridPoint? LlCrd { get; init; }

    /// <summary>Gets the provider's UrCrd field.</summary>
    public GridPoint? UrCrd { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}