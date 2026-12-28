using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS SearchRing data.</summary>
public readonly record struct SearchRing : IProviderData
{
    /// <summary>Gets the provider's CCrd field.</summary>
    public GridPoint? CCrd { get; init; }

    /// <summary>Gets the provider's MaxDist field.</summary>
    public int? MaxDist { get; init; }

    /// <summary>Gets the provider's MinDist field.</summary>
    public int? MinDist { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}