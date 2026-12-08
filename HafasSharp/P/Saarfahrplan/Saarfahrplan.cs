namespace HafasSharp.P.Saarfahrplan;

/// <summary>Provides the built-in <c>saarfahrplan</c> HAFAS profile.</summary>
public static class Saarfahrplan
{
    /// <summary>Creates the built-in <c>saarfahrplan</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("saarfahrplan");
    }
}