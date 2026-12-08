namespace HafasSharp.P.IrishRail;

/// <summary>Provides the built-in <c>irish-rail</c> HAFAS profile.</summary>
public static class IrishRail
{
    /// <summary>Creates the built-in <c>irish-rail</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("irish-rail");
    }
}