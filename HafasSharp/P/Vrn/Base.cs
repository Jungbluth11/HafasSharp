namespace HafasSharp.P.Vrn;

/// <summary>Provides the built-in <c>vrn</c> HAFAS profile.</summary>
public static class Base
{
    /// <summary>Creates the built-in <c>vrn</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("vrn");
    }
}