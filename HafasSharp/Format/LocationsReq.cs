using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Format;

/// <summary>Builds a <c>LocMatch</c> service request.</summary>
public static class LocationsReq
{
    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest Format(string query, int results = 5, bool fuzzy = true, bool stops = true,
        bool addresses = true, bool pointsOfInterest = true, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatJson(query, results, fuzzy, stops, addresses, pointsOfInterest);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>LocMatch</c> service request.</summary>
    /// <param name="query">The search text.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="fuzzy">Whether to allow approximate matches.</param>
    /// <param name="stops">Whether to include stations and stops.</param>
    /// <param name="addresses">Whether to include addresses.</param>
    /// <param name="pointsOfInterest">Whether to include points of interest.</param>
    /// <returns>The mgate service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatJson(string query, int results = 5, bool fuzzy = true,
        bool stops = true, bool addresses = true, bool pointsOfInterest = true)
    {
        return RequestFormatting.FormatLocationsRequestJson(query, results, fuzzy, stops, addresses, pointsOfInterest);
    }
}