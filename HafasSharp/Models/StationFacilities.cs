using System.Text.Json;
using System.Text.Json.Serialization;

namespace HafasSharp.Models;

/// <summary>Represents provider data for StationFacilities.</summary>
public readonly record struct StationFacilities : IProviderData
{
    /// <summary>Gets the provider's BicycleParkingRacks field when available.</summary>
    public FacilityValue? BicycleParkingRacks { get; init; }

    /// <summary>Gets the provider's BoardingAid field when available.</summary>
    public FacilityValue? BoardingAid { get; init; }

    /// <summary>Gets the provider's LocalPublicTransport field when available.</summary>
    public FacilityValue? LocalPublicTransport { get; init; }

    /// <summary>Gets the provider's Lockers field when available.</summary>
    public FacilityValue? Lockers { get; init; }

    /// <summary>Gets the provider's ParkingLots field when available.</summary>
    public FacilityValue? ParkingLots { get; init; }

    /// <summary>Gets the provider's StepFreeAccess field when available.</summary>
    public FacilityValue? StepFreeAccess { get; init; }

    /// <summary>Gets the provider's Taxis field when available.</summary>
    public FacilityValue? Taxis { get; init; }

    /// <summary>Gets the provider's ThreeSCentre field when available.</summary>
    [JsonPropertyName("3SZentrale")]
    public FacilityValue? ThreeSCentre { get; init; }

    /// <summary>Gets the provider's Toilets field when available.</summary>
    public FacilityValue? Toilets { get; init; }

    /// <summary>Gets the provider's TravelShop field when available.</summary>
    public FacilityValue? TravelShop { get; init; }

    /// <inheritdoc />
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ProviderFields { get; init; }
}