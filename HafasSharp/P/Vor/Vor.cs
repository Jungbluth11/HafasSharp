namespace HafasSharp.P.Vor;

/// <summary>Provides the built-in <c>vor</c> HAFAS profile.</summary>
public static class Vor
{
    /// <summary>Creates the built-in <c>vor</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("vor");
    }
}