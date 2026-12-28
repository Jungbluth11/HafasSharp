namespace HafasSharp.Models;

/// <summary>Exposes typed provider details for Journey records.</summary>
public interface IJourneyFares : IProviderData
{
    /// <summary>Gets the provider's Price field when available.</summary>
    FarePrice? Price { get; }

    /// <summary>Gets the provider's Tickets field when available.</summary>
    Ticket[]? Tickets { get; }
}