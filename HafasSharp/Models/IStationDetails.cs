namespace HafasSharp.Models;

/// <summary>Exposes typed provider details for Stop records.</summary>
public interface IStationDetails : IProviderData
{
    /// <summary>Gets the provider's Facilities field when available.</summary>
    StationFacilities? Facilities { get; }

    /// <summary>Gets the provider's Grids field when available.</summary>
    StationGrid[]? Grids { get; }

    /// <summary>Gets the provider's ReisezentrumOpeningHours field when available.</summary>
    TravelCentreHours? ReisezentrumOpeningHours { get; }

    /// <summary>Gets the provider's StationDhid field when available.</summary>
    string? StationDhid { get; }
}