using System.Text.Json.Nodes;

namespace HafasSharp.Format;

/// <summary>Builds mgate requests for trip details and connection searches.</summary>
public static class TripReq
{
    /// <summary>Builds a <c>JourneyDetails</c> request for a trip ID.</summary>
    /// <param name="journeyId">The provider's trip ID.</param>
    /// <param name="polyline">Whether to include route geometry.</param>
    /// <returns>The mgate service object for <c>svcReqL</c>.</returns>
    public static JsonObject Format(string journeyId, bool polyline = false)
    {
        return RequestFormatting.FormatTripRequest(journeyId, polyline);
    }

    /// <summary>Builds a <c>TripSearch</c> request between station IDs.</summary>
    /// <param name="fromId">The provider's origin station ID.</param>
    /// <param name="toId">The provider's destination station ID.</param>
    /// <param name="when">The reference time for the request.</param>
    /// <param name="arriveBy">Whether to search by arrival deadline. Requires provider support.</param>
    /// <param name="transfers">The maximum number of transfers. Use <c>-1</c> for the provider default.</param>
    /// <param name="transferTimeMinutes">The minimum transfer time in minutes.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="contextToken">An optional earlier or later search reference.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="productFilters">Optional mgate product filters.</param>
    /// <returns>The mgate service object for <c>svcReqL</c>.</returns>
    public static JsonObject Search(string fromId, string toId, DateTimeOffset when, bool arriveBy = false,
        int transfers = -1, int transferTimeMinutes = 0, int? results = null, string? contextToken = null,
        bool stopovers = false, bool polylines = false, JsonArray? productFilters = null)
    {
        return RequestFormatting.FormatTripSearchRequest(fromId, toId, when, arriveBy, transfers, transferTimeMinutes,
            results, contextToken, stopovers, polylines, productFilters);
    }
}