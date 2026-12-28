using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Parse;

/// <summary>Parses an arrival from a station board.</summary>
public static class Arrival
{
    /// <summary>Returns the built-in Models.BoardEntry model for this operation.</summary>
    public static BoardEntry Parse(JsonObject raw, TimeZoneInfo? timeZone = null, bool includeRemarks = true,
        bool includeStopovers = false, JsonArray? locations = null, bool includeSubStops = true, bool includeEntrances = true,
        bool includeLinesOfStops = false, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result =
            ParseJson(raw, timeZone, includeRemarks, includeStopovers, locations, includeSubStops, includeEntrances,
                includeLinesOfStops);

        return result.Deserialize<BoardEntry>(StructResult.Options);
    }

    /// <summary>Parses an arrival from a station board.</summary>
    /// <param name="raw">The raw HAFAS station board arrival.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="includeRemarks">Whether to include parsed remarks.</param>
    /// <param name="includeStopovers">Whether to include intermediate stops.</param>
    /// <param name="locations">The optional shared location table used to resolve location references.</param>
    /// <param name="includeSubStops">Whether to include sub-stops.</param>
    /// <param name="includeEntrances">Whether to include entrances.</param>
    /// <param name="includeLinesOfStops">Whether to include lines serving parsed stops.</param>
    /// <returns>The parsed arrival entry.</returns>
    public static JsonObject ParseJson(JsonObject raw, TimeZoneInfo? timeZone = null, bool includeRemarks = true,
        bool includeStopovers = false, JsonArray? locations = null, bool includeSubStops = true,
        bool includeEntrances = true, bool includeLinesOfStops = false)
    {
        return ArrivalOrDeparture.Parse(raw, false, timeZone ?? TimeZoneInfo.Utc, includeRemarks,
            includeStopovers, locations, includeSubStops, includeEntrances, includeLinesOfStops);
    }
}