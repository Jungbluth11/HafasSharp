using System.Text.Json.Nodes;

namespace HafasSharp.Format;

/// <summary>Builds a <c>LineMatch</c> service request.</summary>
public static class LinesReq
{
    /// <summary>Builds a <c>LineMatch</c> service request.</summary>
    /// <param name="query">The search text.</param>
    /// <returns>The mgate service object for <c>svcReqL</c>.</returns>
    public static JsonObject Format(string query)
    {
        return RequestFormatting.FormatLinesRequest(query);
    }
}