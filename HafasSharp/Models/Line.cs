using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS Line data.</summary>
public readonly record struct Line : IProviderData
{
    /// <summary>Gets the AdditionalName value when supplied by the provider.</summary>
    public string? AdditionalName { get; init; }

    /// <summary>Gets the AdminCode value when supplied by the provider.</summary>
    public string? AdminCode { get; init; }

    /// <summary>Gets the Id value when supplied by the provider.</summary>
    public string? Id { get; init; }

    /// <summary>Gets the Mode value when supplied by the provider.</summary>
    public string? Mode { get; init; }

    /// <summary>Gets the Name value when supplied by the provider.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the Operator value when supplied by the provider.</summary>
    public Operator? Operator { get; init; }

    /// <summary>Gets the Product value when supplied by the provider.</summary>
    public string? Product { get; init; }

    /// <summary>Gets the ProductName value when supplied by the provider.</summary>
    public string? ProductName { get; init; }

    /// <summary>Gets the Public value when supplied by the provider.</summary>
    public bool? Public { get; init; }

    /// <summary>Gets the Type value when supplied by the provider.</summary>
    public string? Type { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}