using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS Coordinates data.</summary>
public readonly record struct Coordinates : IProviderData
{
    /// <summary>Gets the Address value when supplied by the provider.</summary>
    public string? Address { get; init; }

    /// <summary>Gets the Id value when supplied by the provider.</summary>
    public string? Id { get; init; }

    /// <summary>Gets the Latitude value when supplied by the provider.</summary>
    public double? Latitude { get; init; }

    /// <summary>Gets the Longitude value when supplied by the provider.</summary>
    public double? Longitude { get; init; }

    /// <summary>Gets the Name value when supplied by the provider.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the Type value when supplied by the provider.</summary>
    public string? Type { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}