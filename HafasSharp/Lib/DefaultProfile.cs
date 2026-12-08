namespace HafasSharp.Lib;

/// <summary>Provides baseline profiles for custom mgate endpoints.</summary>
public static class DefaultProfile
{
    /// <summary>Creates a baseline profile for an mgate endpoint without provider-specific settings.</summary>
    /// <param name="endpoint">The absolute HTTP or HTTPS mgate endpoint URI.</param>
    /// <param name="language">The default request language code.</param>
    /// <param name="timeZoneId">The system time zone ID used for timetable values.</param>
    /// <returns>A profile for the supplied endpoint.</returns>
    public static HafasProfile Create(Uri endpoint, string language = "en", string timeZoneId = "UTC")
    {
        return new()
        {
            Endpoint = endpoint ?? throw new ArgumentNullException(nameof(endpoint)),
            Language = language,
            TimeZoneId = timeZoneId
        };
    }
}