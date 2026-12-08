namespace HafasSharp.Parse;

/// <summary>Resolves effective, scheduled, and forecast platform assignments.</summary>
public static class Platform
{
    /// <summary>Selects the current platform using the forecast when available.</summary>
    /// <param name="planned">The scheduled platform.</param>
    /// <param name="prognosed">The forecast platform.</param>
    /// <param name="cancelled">Whether the event was cancelled.</param>
    /// <returns>The effective and scheduled platforms, plus the forecast platform separately for cancelled events.</returns>
    public static (string? Platform, string? PlannedPlatform, string? PrognosedPlatform) Parse(
        string? planned, string? prognosed, bool cancelled = false)
    {
        planned = string.IsNullOrEmpty(planned) ? null : planned;
        prognosed = string.IsNullOrEmpty(prognosed) ? null : prognosed;

        return (cancelled ? null : prognosed ?? planned, planned, cancelled ? prognosed : null);
    }
}