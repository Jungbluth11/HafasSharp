namespace HafasSharp.P.Vsn;

/// <summary>Provides the built-in <c>vsn</c> HAFAS profile.</summary>
public static class Base
{
    /// <summary>Creates the built-in <c>vsn</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("vsn");
    }
}