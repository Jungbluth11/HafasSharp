using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents HAFAS Stop data.</summary>
public readonly record struct Stop : IStationDetails
{
    /// <summary>Gets the Address value when supplied by the provider.</summary>
    public string? Address { get; init; }

    /// <summary>Gets the Distance value when supplied by the provider.</summary>
    public double? Distance { get; init; }

    /// <summary>Gets the Entrances value when supplied by the provider.</summary>
    public Stop[]? Entrances { get; init; }

    /// <summary>Gets the Id value when supplied by the provider.</summary>
    public string? Id { get; init; }

    /// <summary>Gets the Ids value when supplied by the provider.</summary>
    public Dictionary<string, string>? Ids { get; init; }

    /// <summary>Gets the IsMeta value when supplied by the provider.</summary>
    public bool? IsMeta { get; init; }

    /// <summary>Gets the Latitude value when supplied by the provider.</summary>
    public double? Latitude { get; init; }

    /// <summary>Gets the Lines value when supplied by the provider.</summary>
    public Line[]? Lines { get; init; }

    /// <summary>Gets the Location value when supplied by the provider.</summary>
    public Coordinates? Location { get; init; }

    /// <summary>Gets the Longitude value when supplied by the provider.</summary>
    public double? Longitude { get; init; }

    /// <summary>Gets the Name value when supplied by the provider.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the Poi value when supplied by the provider.</summary>
    public bool? Poi { get; init; }

    /// <summary>Gets the Products value when supplied by the provider.</summary>
    public Dictionary<string, bool>? Products { get; init; }

    /// <summary>Gets the Stops value when supplied by the provider.</summary>
    public Stop[]? Stops { get; init; }

    /// <summary>Gets the Type value when supplied by the provider.</summary>
    public string? Type { get; init; }

    /// <summary>Gets the provider's StationDhid field when available.</summary>
    [JsonPropertyName("stationDHID")]
    public string? StationDhid { get; init; }

    /// <summary>Gets the provider's Facilities field when available.</summary>
    public StationFacilities? Facilities { get; init; }

    /// <summary>Gets the provider's ReisezentrumOpeningHours field when available.</summary>
    public TravelCentreHours? ReisezentrumOpeningHours { get; init; }

    /// <summary>Gets the provider's Grids field when available.</summary>
    public StationGrid[]? Grids { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}