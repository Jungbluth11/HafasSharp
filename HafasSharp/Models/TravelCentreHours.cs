using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents provider data for TravelCentreHours.</summary>
public readonly record struct TravelCentreHours : IProviderData
{
    /// <summary>Gets the provider's Dienstag field when available.</summary>
    [JsonPropertyName("Dienstag")]
    public string? Dienstag { get; init; }

    /// <summary>Gets the provider's Donnerstag field when available.</summary>
    [JsonPropertyName("Donnerstag")]
    public string? Donnerstag { get; init; }

    /// <summary>Gets the provider's Freitag field when available.</summary>
    [JsonPropertyName("Freitag")]
    public string? Freitag { get; init; }

    /// <summary>Gets the provider's Mittwoch field when available.</summary>
    [JsonPropertyName("Mittwoch")]
    public string? Mittwoch { get; init; }

    /// <summary>Gets the provider's Montag field when available.</summary>
    [JsonPropertyName("Montag")]
    public string? Montag { get; init; }

    /// <summary>Gets the provider's Raw field when available.</summary>
    public string[][]? Raw { get; init; }

    /// <summary>Gets the provider's Samstag field when available.</summary>
    [JsonPropertyName("Samstag")]
    public string? Samstag { get; init; }

    /// <summary>Gets the provider's Sonntag field when available.</summary>
    [JsonPropertyName("Sonntag")]
    public string? Sonntag { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}