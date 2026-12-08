namespace HafasSharp.P.MobilNrw;

/// <summary>Provides the built-in <c>mobil-nrw</c> HAFAS profile.</summary>
public static class MobilNrw
{
    /// <summary>Creates the built-in <c>mobil-nrw</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("mobil-nrw");
    }
}