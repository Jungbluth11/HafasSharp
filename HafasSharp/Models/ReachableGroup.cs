using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS ReachableGroup data.</summary>
public readonly record struct ReachableGroup : IProviderData
{
    /// <summary>Gets the Duration value when supplied by the provider.</summary>
    public int? Duration { get; init; }

    /// <summary>Gets the Stations value when supplied by the provider.</summary>
    public Stop[]? Stations { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}