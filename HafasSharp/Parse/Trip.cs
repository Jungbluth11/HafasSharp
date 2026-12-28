using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HafasSharp.Parse;

/// <summary>Parses details of an individual vehicle trip.</summary>
public static class Trip
{
    /// <summary>Returns the built-in Models.Trip model for this operation.</summary>
    public static Models.Trip Parse(JsonObject raw, TimeZoneInfo? timeZone = null, JsonArray? locations = null,
        bool includeScheduledDays = false, string? timetableStart = null, string? timetableEnd = null,
        bool includeStopovers = false, bool includeRemarks = false, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result =
            ParseJson(raw, timeZone, locations, includeScheduledDays, timetableStart, timetableEnd, includeStopovers,
                includeRemarks);

        return result.Deserialize<Models.Trip>(StructResult.Options);
    }

    /// <summary>Parses details of an individual vehicle trip.</summary>
    /// <param name="raw">The raw HAFAS trip.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="locations">The optional shared location table used to resolve location references.</param>
    /// <param name="includeScheduledDays">Whether to decode scheduled service dates.</param>
    /// <param name="timetableStart">The first date of the timetable period.</param>
    /// <param name="timetableEnd">The last date of the timetable period.</param>
    /// <param name="includeStopovers">Whether to include intermediate stops.</param>
    /// <param name="includeRemarks">Whether to include parsed remarks.</param>
    /// <returns>The parsed trip with its endpoints and available stopovers.</returns>
    public static JsonObject ParseJson(JsonObject raw, TimeZoneInfo? timeZone = null, JsonArray? locations = null,
        bool includeScheduledDays = false, string? timetableStart = null, string? timetableEnd = null,
        bool includeStopovers = false, bool includeRemarks = false)
    {
        ArgumentNullException.ThrowIfNull(raw);
        JsonArray stops = raw["stopL"] as JsonArray ?? new JsonArray();
        JsonObject[] parsedStops = stops.OfType<JsonObject>().ToArray();

        (JsonObject Stop, bool HasIndex, int Index)[] indexedStops = parsedStops
            .Select(stop =>
            {
                bool hasIndex = int.TryParse(stop["idx"]?.ToString(), out int index);

                return (Stop: stop, HasIndex: hasIndex, Index: index);
            })
            .Where(item => item.HasIndex)
            .ToArray();

        JsonObject departure = indexedStops.Length > 0
            ? indexedStops.MinBy(item => item.Index).Stop
            : parsedStops.FirstOrDefault() ?? new JsonObject();

        JsonObject arrival = indexedStops.Length > 0
            ? indexedStops.MaxBy(item => item.Index).Stop
            : parsedStops.LastOrDefault() ?? new JsonObject();

        string? date = raw["date"]?.ToString();

        if (string.IsNullOrEmpty(date))
        {
            date = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone ?? TimeZoneInfo.Utc)
                .ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        }

        JsonObject fakeLeg = new()
        {
            ["type"] = "JNY", ["dep"] = departure.DeepClone(), ["arr"] = arrival.DeepClone(), ["jny"] = raw.DeepClone()
        };

        JsonObject leg = JourneyLeg.ParseJson(fakeLeg, date, timeZone ?? TimeZoneInfo.Utc, locations,
            includeStopovers, includeRemarks: includeRemarks);

        JsonObject result = new();

        foreach (KeyValuePair<string, JsonNode?> property in leg)
        {
            result[property.Key] = property.Value?.DeepClone();
        }

        result["id"] = result["tripId"]?.DeepClone();
        result.Remove("tripId");
        result.Remove("reachable");

        if (includeScheduledDays)
        {
            JsonObject[] scheduleEntries = (raw["sDaysL"] as JsonArray)?.OfType<JsonObject>()
                .Where(entry => entry["fLocIdx"]?.ToString() == "0" &&
                                int.TryParse(entry["tLocIdx"]?.ToString(), out int endIndex) && endIndex == stops.Count - 1)
                .ToArray() ?? Array.Empty<JsonObject>();

            string? schedule = scheduleEntries.Length == 1 ? scheduleEntries[0]["sDaysB"]?.ToString() : null;

            result["scheduledDays"] = ScheduledDays.Parse(schedule, timetableStart, timetableEnd) is { } days
                ? JsonSerializer.SerializeToNode(days)
                : null;
        }

        return result;
    }
}