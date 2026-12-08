namespace HafasSharp.P.Nahsh;

/// <summary>Provides the built-in <c>nahsh</c> HAFAS profile.</summary>
public static class Nahsh
{
    /// <summary>Creates the built-in <c>nahsh</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("nahsh");
    }
}