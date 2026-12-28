using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Format;

/// <summary>Builds a <c>StationBoard</c> service request.</summary>
public static class StationBoardReq
{
    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest Format(string stationId, string type, DateTimeOffset when, int durationMinutes = 10,
        int? results = null, JsonArray? productFilters = null, TimeZoneInfo? timeZone = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatJson(stationId, type, when, durationMinutes, results, productFilters, timeZone);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>StationBoard</c> service request.</summary>
    /// <param name="stationId">The provider's station or stop ID.</param>
    /// <param name="type">The station board type, such as <c>DEP</c> or <c>ARR</c>.</param>
    /// <param name="when">The reference time for the request.</param>
    /// <param name="durationMinutes">The search window in minutes.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="productFilters">Optional mgate product filters.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <returns>The mgate service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatJson(string stationId, string type, DateTimeOffset when,
        int durationMinutes = 10, int? results = null, JsonArray? productFilters = null,
        TimeZoneInfo? timeZone = null)
    {
        return RequestFormatting.FormatStationBoardRequestJson(stationId, type, when, durationMinutes, results, productFilters,
            timeZone);
    }
}