namespace HafasSharp.P.DbBusradarNrw;

/// <summary>Provides the built-in <c>db-busradar-nrw</c> HAFAS profile.</summary>
public static class DbBusradarNrw
{
    /// <summary>Creates the built-in <c>db-busradar-nrw</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("db-busradar-nrw");
    }
}