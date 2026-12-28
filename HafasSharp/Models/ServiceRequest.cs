using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS ServiceRequest data.</summary>
public readonly record struct ServiceRequest : IProviderData
{
    /// <summary>Gets the provider's Cfg field.</summary>
    public RequestConfig? Cfg { get; init; }

    /// <summary>Gets the provider's Meth field.</summary>
    public string? Meth { get; init; }

    /// <summary>Gets the provider's Req field.</summary>
    public RequestParameters? Req { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}