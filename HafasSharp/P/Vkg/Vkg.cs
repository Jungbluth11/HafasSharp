namespace HafasSharp.P.Vkg;

/// <summary>Provides the built-in <c>vkg</c> HAFAS profile.</summary>
public static class Vkg
{
    /// <summary>Creates the built-in <c>vkg</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("vkg");
    }
}