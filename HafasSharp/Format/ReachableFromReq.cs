using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Format;

/// <summary>Builds a <c>LocGeoReach</c> service request.</summary>
public static class ReachableFromReq
{
    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest Format(string stationId, DateTimeOffset when, int? maxDurationMinutes = 20,
        int maxTransfers = 5, TimeZoneInfo? timeZone = null, JsonArray? productFilters = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatJson(stationId, when, maxDurationMinutes, maxTransfers, timeZone, productFilters);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>LocGeoReach</c> service request.</summary>
    /// <param name="stationId">The provider's station or stop ID.</param>
    /// <param name="when">The reference time for the request.</param>
    /// <param name="maxDurationMinutes">The maximum journey duration in minutes, or <see langword="null" /> for no limit.</param>
    /// <param name="maxTransfers">The maximum number of transfers.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="productFilters">Optional mgate product filters.</param>
    /// <returns>The mgate service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatJson(string stationId, DateTimeOffset when, int? maxDurationMinutes = 20,
        int maxTransfers = 5, TimeZoneInfo? timeZone = null, JsonArray? productFilters = null)
    {
        return RequestFormatting.FormatReachableFromRequestJson(stationId, when, maxDurationMinutes, maxTransfers, timeZone,
            productFilters);
    }
}