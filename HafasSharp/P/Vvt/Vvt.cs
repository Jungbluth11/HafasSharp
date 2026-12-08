namespace HafasSharp.P.Vvt;

/// <summary>Provides the built-in <c>vvt</c> HAFAS profile.</summary>
public static class Vvt
{
    /// <summary>Creates the built-in <c>vvt</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("vvt");
    }
}