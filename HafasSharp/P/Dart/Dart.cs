namespace HafasSharp.P.Dart;

/// <summary>Provides the built-in <c>dart</c> HAFAS profile.</summary>
public static class Dart
{
    /// <summary>Creates the built-in <c>dart</c> profile.</summary>
    /// <returns>A new profile with the provider's default configuration.</returns>
    public static HafasProfile CreateProfile()
    {
        return ProviderProfiles.Create("dart");
    }
}