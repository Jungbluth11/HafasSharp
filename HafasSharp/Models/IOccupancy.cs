namespace HafasSharp.Models;

/// <summary>Exposes typed provider details for Trip records.</summary>
public interface IOccupancy : IProviderData
{
    /// <summary>Gets the provider's Occupancy field when available.</summary>
    string? Occupancy { get; }
}