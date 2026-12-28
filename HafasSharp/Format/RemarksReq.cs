using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Format;

/// <summary>Builds a <c>HimSearch</c> service request.</summary>
public static class RemarksReq
{
    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest Format(DateTimeOffset? from = null, DateTimeOffset? to = null, int? results = 100,
        bool polylines = false, TimeZoneInfo? timeZone = null, JsonArray? productFilters = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatJson(from, to, results, polylines, timeZone, productFilters);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>HimSearch</c> service request.</summary>
    /// <param name="from">The optional start of the search window.</param>
    /// <param name="to">The optional end of the search window.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="productFilters">Optional mgate product filters.</param>
    /// <returns>The mgate service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatJson(DateTimeOffset? from = null, DateTimeOffset? to = null,
        int? results = 100, bool polylines = false, TimeZoneInfo? timeZone = null, JsonArray? productFilters = null)
    {
        return RequestFormatting.FormatRemarksRequestJson(from, to, results, polylines, timeZone, productFilters);
    }
}