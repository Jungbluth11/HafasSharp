using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS RequestConfig data.</summary>
public readonly record struct RequestConfig : IProviderData
{
    /// <summary>Gets the provider's PolyEnc field.</summary>
    public string? PolyEnc { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}