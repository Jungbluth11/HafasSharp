using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Format;

/// <summary>Builds a <c>LocGeoPos</c> service request.</summary>
public static class NearbyReq
{
    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest Format(double latitude, double longitude, int? distanceMeters = null, int results = 8,
        bool stops = true, bool pointsOfInterest = false, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatJson(latitude, longitude, distanceMeters, results, stops, pointsOfInterest);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>LocGeoPos</c> service request.</summary>
    /// <param name="latitude">The latitude in decimal degrees.</param>
    /// <param name="longitude">The longitude in decimal degrees.</param>
    /// <param name="distanceMeters">The search radius in meters. Use <see langword="null" /> or zero for no limit.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="stops">Whether to include stations and stops.</param>
    /// <param name="pointsOfInterest">Whether to include points of interest.</param>
    /// <returns>The mgate service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatJson(double latitude, double longitude, int? distanceMeters = null,
        int results = 8, bool stops = true, bool pointsOfInterest = false)
    {
        return RequestFormatting.FormatNearbyRequestJson(latitude, longitude, distanceMeters, results, stops, pointsOfInterest);
    }
}