using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS Remark data.</summary>
public readonly record struct Remark : IProviderData
{
    /// <summary>Gets the Code value when supplied by the provider.</summary>
    public string? Code { get; init; }

    /// <summary>Gets the End value when supplied by the provider.</summary>
    public string? End { get; init; }

    /// <summary>Gets the Id value when supplied by the provider.</summary>
    public string? Id { get; init; }

    /// <summary>Gets the Start value when supplied by the provider.</summary>
    public string? Start { get; init; }

    /// <summary>Gets the Summary value when supplied by the provider.</summary>
    public string? Summary { get; init; }

    /// <summary>Gets the Text value when supplied by the provider.</summary>
    public string? Text { get; init; }

    /// <summary>Gets the TripId value when supplied by the provider.</summary>
    public string? TripId { get; init; }

    /// <summary>Gets the Type value when supplied by the provider.</summary>
    public string? Type { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}