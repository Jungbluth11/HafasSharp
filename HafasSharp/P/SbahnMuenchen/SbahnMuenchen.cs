namespace HafasSharp.P.SbahnMuenchen;

/// <summary>Provides the built-in <c>sbahn-muenchen</c> HAFAS profile.</summary>
public static class SbahnMuenchen
{
    /// <summary>Creates the built-in <c>sbahn-muenchen</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("sbahn-muenchen");
    }
}