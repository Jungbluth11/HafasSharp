namespace HafasSharp.P.MobiliteitLu;

/// <summary>Provides the built-in <c>mobiliteit-lu</c> HAFAS profile.</summary>
public static class MobiliteitLu
{
    /// <summary>Creates the built-in <c>mobiliteit-lu</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("mobiliteit-lu");
    }
}