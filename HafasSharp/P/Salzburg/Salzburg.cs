namespace HafasSharp.P.Salzburg;

/// <summary>Provides the built-in <c>salzburg</c> HAFAS profile.</summary>
public static class Salzburg
{
    /// <summary>Creates the built-in <c>salzburg</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("salzburg");
    }
}