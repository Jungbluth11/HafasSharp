using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS RequestLocation data.</summary>
public readonly record struct RequestLocation : IProviderData
{
    /// <summary>Gets the provider's Lid field.</summary>
    public string? Lid { get; init; }

    /// <summary>Gets the provider's Name field.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the provider's Type field.</summary>
    public string? Type { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}