using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Format;

/// <summary>Builds a <c>LineMatch</c> service request.</summary>
public static class LinesReq
{
    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest Format(string query, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatJson(query);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>LineMatch</c> service request.</summary>
    /// <param name="query">The search text.</param>
    /// <returns>The mgate service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatJson(string query)
    {
        return RequestFormatting.FormatLinesRequestJson(query);
    }
}