using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Lib;

/// <summary>Extracts a section of a parsed journey leg.</summary>
public static class SliceLeg
{
    /// <summary>Returns the built-in Leg model for this operation.</summary>
    public static Leg Parse(JsonObject leg, JsonObject from, JsonObject to, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = ParseJson(leg, from, to);

        return result.Deserialize<Leg>(StructResult.Options);
    }

    /// <summary>Copies a leg between two stopovers, including both endpoints.</summary>
    /// <param name="leg">The parsed leg containing a <c>stopovers</c> array.</param>
    /// <param name="from">The first stop to keep.</param>
    /// <param name="to">The last stop to keep.</param>
    /// <returns>A copy of the leg with the selected stopovers and updated boundary fields.</returns>
    /// <exception cref="InvalidOperationException">The leg has no stopover array.</exception>
    /// <exception cref="ArgumentException">Either stop is absent or the destination precedes the origin.</exception>
    public static JsonObject ParseJson(JsonObject leg, JsonObject from, JsonObject to)
    {
        ArgumentNullException.ThrowIfNull(leg);
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);

        if (leg["stopovers"] is not JsonArray stopovers)
        {
            throw new InvalidOperationException("leg.stopovers must be an array.");
        }

        int fromIndex = -1;
        int toIndex = -1;

        for (int index = 0; index < stopovers.Count; index++)
        {
            JsonObject? stop = stopovers[index]?["stop"] as JsonObject;

            if (stop is null)
            {
                continue;
            }

            if (fromIndex < 0 && Matches(from, stop))
            {
                fromIndex = index;
            }

            if (toIndex < 0 && Matches(to, stop))
            {
                toIndex = index;
            }
        }

        if (fromIndex < 0)
        {
            throw new ArgumentException("from not found in stopovers", nameof(from));
        }

        if (toIndex < 0)
        {
            throw new ArgumentException("to not found in stopovers", nameof(to));
        }

        if (fromIndex > toIndex)
        {
            throw new ArgumentException("from must occur before to in stopovers.");
        }

        if (fromIndex == 0 && toIndex == stopovers.Count - 1)
        {
            return (JsonObject)leg.DeepClone();
        }

        JsonObject result = (JsonObject)leg.DeepClone();
        JsonArray sliced = new();

        for (int index = fromIndex; index <= toIndex; index++)
        {
            sliced.Add(stopovers[index]?.DeepClone());
        }

        result["stopovers"] = sliced;
        JsonObject first = stopovers[fromIndex] as JsonObject ?? throw new InvalidOperationException("Invalid stopover.");
        JsonObject last = stopovers[toIndex] as JsonObject ?? throw new InvalidOperationException("Invalid stopover.");
        CopyFields(result, first, "origin", "departure", "departureDelay", "scheduledDeparture", "departurePlatform");
        CopyFields(result, last, "destination", "arrival", "arrivalDelay", "scheduledArrival", "arrivalPlatform");

        return result;
    }

    private static void CopyFields(JsonObject target, JsonObject stopover, params string[] fields)
    {
        foreach (string field in fields)
        {
            target[field] = stopover[field]?.DeepClone();
        }
    }

    private static bool Matches(JsonObject requested, JsonObject stop)
    {
        string? id = requested["id"]?.ToString();

        if (!string.IsNullOrEmpty(id) && id == stop["id"]?.ToString())
        {
            return true;
        }

        string? requestedStationId = (requested["station"] as JsonObject)?["id"]?.ToString();
        string? stationId = (stop["station"] as JsonObject)?["id"]?.ToString();

        return !string.IsNullOrEmpty(requestedStationId) && requestedStationId == stationId;
    }
}