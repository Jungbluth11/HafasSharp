namespace HafasSharp.P.Ooevv;

/// <summary>Provides the built-in <c>ooevv</c> HAFAS profile.</summary>
public static class Ooevv
{
    /// <summary>Creates the built-in <c>ooevv</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("ooevv");
    }
}