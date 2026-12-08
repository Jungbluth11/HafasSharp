using System.Text.Json.Nodes;

namespace HafasSharp.Format;

/// <summary>Builds a <c>LocGeoPos</c> service request.</summary>
public static class NearbyReq
{
    /// <summary>Builds a <c>LocGeoPos</c> service request.</summary>
    /// <param name="latitude">The latitude in decimal degrees.</param>
    /// <param name="longitude">The longitude in decimal degrees.</param>
    /// <param name="distanceMeters">The search radius in meters. Use <see langword="null"/> or zero for no limit.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="stops">Whether to include stations and stops.</param>
    /// <param name="pointsOfInterest">Whether to include points of interest.</param>
    /// <returns>The mgate service object for <c>svcReqL</c>.</returns>
    public static JsonObject Format(double latitude, double longitude, int? distanceMeters = null,
        int results = 8, bool stops = true, bool pointsOfInterest = false)
    {
        return RequestFormatting.FormatNearbyRequest(latitude, longitude, distanceMeters, results, stops, pointsOfInterest);
    }
}