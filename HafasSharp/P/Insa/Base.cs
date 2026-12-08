namespace HafasSharp.P.Insa;

/// <summary>Provides the built-in <c>insa</c> HAFAS profile.</summary>
public static class Base
{
    /// <summary>Creates the built-in <c>insa</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("insa");
    }
}