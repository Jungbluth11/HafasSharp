using System.Text.Json.Nodes;

namespace HafasSharp.Format;

/// <summary>Builds a <c>HimSearch</c> service request.</summary>
public static class RemarksReq
{
    /// <summary>Builds a <c>HimSearch</c> service request.</summary>
    /// <param name="from">The optional start of the search window.</param>
    /// <param name="to">The optional end of the search window.</param>
    /// <param name="results">The maximum number of results.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="productFilters">Optional mgate product filters.</param>
    /// <returns>The mgate service object for <c>svcReqL</c>.</returns>
    public static JsonObject Format(DateTimeOffset? from = null, DateTimeOffset? to = null,
        int? results = 100, bool polylines = false, TimeZoneInfo? timeZone = null, JsonArray? productFilters = null)
    {
        return RequestFormatting.FormatRemarksRequest(from, to, results, polylines, timeZone, productFilters);
    }
}