namespace HafasSharp.P.Sncb;

/// <summary>Provides the built-in <c>sncb</c> HAFAS profile.</summary>
public static class Sncb
{
    /// <summary>Creates the built-in <c>sncb</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("sncb");
    }
}