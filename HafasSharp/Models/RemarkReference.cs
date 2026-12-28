using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS RemarkReference data.</summary>
public readonly record struct RemarkReference : IProviderData
{
    /// <summary>Gets the provider's FromLocX field.</summary>
    public int? FromLocX { get; init; }

    /// <summary>Gets the provider's Hint field.</summary>
    public Remark? Hint { get; init; }

    /// <summary>Gets the provider's ToLocX field.</summary>
    public int? ToLocX { get; init; }

    /// <summary>Gets the provider's Warning field.</summary>
    public Remark? Warning { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}