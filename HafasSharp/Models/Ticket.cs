using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents provider data for Ticket.</summary>
public readonly record struct Ticket : IProviderData
{
    /// <summary>Gets the provider's AddData field when available.</summary>
    public string? AddData { get; init; }

    /// <summary>Gets the provider's AddDataTicketDetails field when available.</summary>
    public string? AddDataTicketDetails { get; init; }

    /// <summary>Gets the provider's AddDataTicketInfo field when available.</summary>
    public string? AddDataTicketInfo { get; init; }

    /// <summary>Gets the provider's AddDataTravelInfo field when available.</summary>
    public string? AddDataTravelInfo { get; init; }

    /// <summary>Gets the provider's Amount field when available.</summary>
    public decimal? Amount { get; init; }

    /// <summary>Gets the provider's Currency field when available.</summary>
    public string? Currency { get; init; }

    /// <summary>Gets the provider's Description field when available.</summary>
    public string? Description { get; init; }

    /// <summary>Gets the provider's FirstClass field when available.</summary>
    public bool? FirstClass { get; init; }

    /// <summary>Gets the provider's Hint field when available.</summary>
    public string? Hint { get; init; }

    /// <summary>Gets the provider's Name field when available.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the provider's Price field when available.</summary>
    public FarePrice? Price { get; init; }

    /// <summary>Gets the provider's PriceObj field when available.</summary>
    public FarePrice? PriceObj { get; init; }

    /// <summary>Gets the provider's Tariff field when available.</summary>
    public string? Tariff { get; init; }

    /// <summary>Gets the provider's Tickets field when available.</summary>
    public Ticket[]? Tickets { get; init; }

    /// <summary>Gets the provider's Url field when available.</summary>
    public string? Url { get; init; }

    /// <summary>Gets the provider's Variant field when available.</summary>
    public string? Variant { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}