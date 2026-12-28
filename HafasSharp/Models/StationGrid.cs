using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents provider data for StationGrid.</summary>
public readonly record struct StationGrid : IProviderData
{
    /// <summary>Gets the provider's Rows field when available.</summary>
    public string[][]? Rows { get; init; }

    /// <summary>Gets the provider's Title field when available.</summary>
    public string? Title { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}