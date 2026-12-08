using System.Text.Json.Nodes;

namespace HafasSharp.Format;

/// <summary>Builds a <c>LocDetails</c> service request.</summary>
public static class StopReq
{
    /// <summary>Builds a <c>LocDetails</c> service request.</summary>
    /// <param name="stopId">The provider's station or stop ID.</param>
    /// <returns>The mgate service object for <c>svcReqL</c>.</returns>
    public static JsonObject Format(string stopId)
    {
        return RequestFormatting.FormatStopRequest(stopId);
    }
}