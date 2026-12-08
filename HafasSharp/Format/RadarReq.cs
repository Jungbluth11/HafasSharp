using System.Text.Json.Nodes;

namespace HafasSharp.Format;

/// <summary>Builds a <c>JourneyGeoPos</c> service request.</summary>
public static class RadarReq
{
    /// <summary>Builds a <c>JourneyGeoPos</c> service request.</summary>
    /// <param name="north">The northern latitude in decimal degrees.</param>
    /// <param name="west">The western longitude in decimal degrees.</param>
    /// <param name="south">The southern latitude in decimal degrees.</param>
    /// <param name="east">The eastern longitude in decimal degrees.</param>
    /// <param name="when">The reference time for the request.</param>
    /// <param name="durationSeconds">The observation window in seconds.</param>
    /// <param name="frames">The number of position frames requested.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="productFilters">Optional mgate product filters.</param>
    /// <param name="journeyId">An optional provider trip ID to restrict results to.</param>
    /// <returns>The mgate service object for <c>svcReqL</c>.</returns>
    public static JsonObject Format(double north, double west, double south, double east, DateTimeOffset when,
        double durationSeconds = 30, int frames = 3, int results = 256,
        TimeZoneInfo? timeZone = null, JsonArray? productFilters = null, string? journeyId = null)
    {
        return RequestFormatting.FormatRadarRequest(north, west, south, east, when, durationSeconds, frames,
            results, timeZone, productFilters, journeyId);
    }
}