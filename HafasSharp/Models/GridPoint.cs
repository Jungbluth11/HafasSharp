using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS GridPoint data.</summary>
public readonly record struct GridPoint : IProviderData
{
    /// <summary>Gets the provider's X field.</summary>
    public int? X { get; init; }

    /// <summary>Gets the provider's Y field.</summary>
    public int? Y { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}