using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents provider data for FarePrice.</summary>
public readonly record struct FarePrice : IProviderData
{
    /// <summary>Gets the provider's Amount field when available.</summary>
    public decimal? Amount { get; init; }

    /// <summary>Gets the provider's Currency field when available.</summary>
    public string? Currency { get; init; }

    /// <summary>Gets the provider's Hint field when available.</summary>
    public string? Hint { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}