namespace HafasSharp.P.Cmta;

/// <summary>Provides the built-in <c>cmta</c> HAFAS profile.</summary>
public static class Base
{
    /// <summary>Creates the built-in <c>cmta</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("cmta");
    }
}