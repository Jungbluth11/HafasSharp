namespace HafasSharp.P.Rejseplanen;

/// <summary>Provides the built-in <c>rejseplanen</c> HAFAS profile.</summary>
public static class Rejseplanen
{
    /// <summary>Creates the built-in <c>rejseplanen</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("rejseplanen");
    }
}