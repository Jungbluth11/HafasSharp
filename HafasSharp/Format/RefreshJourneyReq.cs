using System.Text.Json.Nodes;

namespace HafasSharp.Format;

/// <summary>Builds a <c>Reconstruction</c> service request.</summary>
public static class RefreshJourneyReq
{
    /// <summary>Builds a <c>Reconstruction</c> service request.</summary>
    /// <param name="contextToken">The reconstruction token of the journey.</param>
    /// <param name="stopovers">Whether to include intermediate stops.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="tickets">Whether to request fares and ticket offers.</param>
    /// <returns>The mgate service object for <c>svcReqL</c>.</returns>
    public static JsonObject Format(string contextToken, bool stopovers = false, bool polylines = false, bool tickets = false)
    {
        return RequestFormatting.FormatRefreshJourneyRequest(contextToken, stopovers, polylines, tickets);
    }
}