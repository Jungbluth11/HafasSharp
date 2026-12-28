using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS RequestFilter data.</summary>
public readonly record struct RequestFilter : IProviderData
{
    /// <summary>Gets the provider's Meta field.</summary>
    public string? Meta { get; init; }

    /// <summary>Gets the provider's Mode field.</summary>
    public string? Mode { get; init; }

    /// <summary>Gets the provider's Type field.</summary>
    public string? Type { get; init; }

    /// <summary>Gets the provider's Value field.</summary>
    public string? Value { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}