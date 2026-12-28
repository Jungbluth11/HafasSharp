using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS Icon data.</summary>
public readonly record struct Icon : IProviderData
{
    /// <summary>Gets the provider's BgColor field.</summary>
    public JsonElement? BgColor { get; init; }

    /// <summary>Gets the provider's FgColor field.</summary>
    public JsonElement? FgColor { get; init; }

    /// <summary>Gets the provider's Title field.</summary>
    public string? Title { get; init; }

    /// <summary>Gets the provider's Type field.</summary>
    public string? Type { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}