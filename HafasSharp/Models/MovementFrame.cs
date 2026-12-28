using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents provider data for MovementFrame.</summary>
public readonly record struct MovementFrame : IProviderData
{
    /// <summary>Gets the provider's Destination field when available.</summary>
    public Stop? Destination { get; init; }

    /// <summary>Gets the provider's Origin field when available.</summary>
    public Stop? Origin { get; init; }

    /// <summary>Gets the provider's T field when available.</summary>
    public long? T { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}