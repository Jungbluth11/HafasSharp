using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Format;

/// <summary>Builds a <c>LocDetails</c> service request.</summary>
public static class StopReq
{
    /// <summary>Returns the built-in ServiceRequest model for this operation.</summary>
    public static ServiceRequest Format(string stopId, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatJson(stopId);

        return result.Deserialize<ServiceRequest>(StructResult.Options);
    }

    /// <summary>Builds a <c>LocDetails</c> service request.</summary>
    /// <param name="stopId">The provider's station or stop ID.</param>
    /// <returns>The mgate service object for <c>svcReqL</c>.</returns>
    public static JsonObject FormatJson(string stopId)
    {
        return RequestFormatting.FormatStopRequestJson(stopId);
    }
}