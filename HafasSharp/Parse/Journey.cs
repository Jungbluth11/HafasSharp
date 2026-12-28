using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.P.Db;

namespace HafasSharp.Parse;

/// <summary>Parses a connection consisting of one or more legs.</summary>
public static class Journey
{
    /// <summary>Returns the built-in Models.Journey model for this operation.</summary>
    public static Models.Journey Parse(JsonObject raw, TimeZoneInfo? timeZone = null, JsonArray? locations = null,
        bool includeStopovers = false, bool includeDbFareDetails = false, bool firstClass = false, JsonArray? loadFactors = null,
        bool includeRemarks = false, string? timetableStart = null, string? timetableEnd = null,
        bool includeScheduledDays = false, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result =
            ParseJson(raw, timeZone, locations, includeStopovers, includeDbFareDetails, firstClass, loadFactors, includeRemarks,
                timetableStart, timetableEnd, includeScheduledDays);

        return result.Deserialize<Models.Journey>(StructResult.Options);
    }

    /// <summary>Parses a connection consisting of one or more legs.</summary>
    /// <param name="raw">The raw HAFAS connection.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="locations">The optional shared location table used to resolve location references.</param>
    /// <param name="includeStopovers">Whether to include intermediate stops.</param>
    /// <param name="includeDbFareDetails">Whether to parse DB fare details.</param>
    /// <param name="firstClass">Whether to use first-class occupancy on profiles that provide class-specific data.</param>
    /// <param name="loadFactors">The optional shared occupancy table.</param>
    /// <param name="includeRemarks">Whether to include parsed remarks.</param>
    /// <param name="timetableStart">The first date of the timetable period.</param>
    /// <param name="timetableEnd">The last date of the timetable period.</param>
    /// <param name="includeScheduledDays">Whether to decode scheduled service dates.</param>
    /// <returns>The parsed journey and its legs.</returns>
    public static JsonObject ParseJson(JsonObject raw, TimeZoneInfo? timeZone = null, JsonArray? locations = null,
        bool includeStopovers = false, bool includeDbFareDetails = false, bool firstClass = false,
        JsonArray? loadFactors = null, bool includeRemarks = false,
        string? timetableStart = null, string? timetableEnd = null, bool includeScheduledDays = false)
    {
        ArgumentNullException.ThrowIfNull(raw);
        string date = raw["date"]?.ToString() ?? throw new FormatException("Journey has no date.");
        TimeZoneInfo zone = timeZone ?? TimeZoneInfo.Utc;
        JsonArray legs = new();

        if (raw["secL"] is JsonArray sections)
        {
            foreach (JsonObject section in sections.OfType<JsonObject>())
            {
                string legDate = date;

                if (section["type"]?.ToString() == "DEVI" && legs.LastOrDefault()?["arrival"] is JsonNode previousArrival &&
                    previousArrival.ToString().Length >= 10)
                {
                    legDate = previousArrival.ToString()[..10].Replace("-", "", StringComparison.Ordinal);
                }

                legs.Add(JourneyLeg.ParseJson(section, legDate, zone, locations,
                    includeStopovers, loadFactors, firstClass, includeRemarks));
            }
        }

        JsonNode? refreshToken = JsonTruthiness.IsTruthy(raw["recon"]?["ctx"])
            ? raw["recon"]!["ctx"]!.DeepClone()
            : JsonTruthiness.IsTruthy(raw["ctxRecon"])
                ? raw["ctxRecon"]!.DeepClone()
                : null;

        JsonObject result = new() {["type"] = "journey", ["legs"] = legs, ["refreshToken"] = refreshToken};

        if (includeRemarks && raw["remarkRefs"] is JsonArray remarkReferences)
        {
            result["remarks"] = FindRemarks.ParsedJson(remarkReferences);
        }

        if (raw["freq"] is JsonObject frequency)
        {
            if (JsonTruthiness.IsTruthy(frequency["minC"]) || JsonTruthiness.IsTruthy(frequency["maxC"]))
            {
                JsonObject cycle = new();

                if (JsonTruthiness.IsTruthy(frequency["minC"]) && Int(frequency["minC"]) is { } min)
                {
                    cycle["min"] = min * 60;
                }

                if (JsonTruthiness.IsTruthy(frequency["maxC"]) && Int(frequency["maxC"]) is { } max)
                {
                    cycle["max"] = max * 60;
                }

                if (JsonTruthiness.IsTruthy(frequency["numC"]))
                {
                    cycle["nr"] = frequency["numC"]?.DeepClone();
                }

                result["cycle"] = cycle;
            }
        }

        if (includeDbFareDetails)
        {
            JourneyParsing.AddFareDetails(result, raw, firstClass);
        }

        if (includeScheduledDays && raw["sDays"] is JsonObject scheduledDayData)
        {
            IReadOnlyDictionary<string, bool>? scheduledDays =
                ScheduledDays.Parse(scheduledDayData["sDaysB"]?.ToString(), timetableStart, timetableEnd);

            if (scheduledDays is null)
            {
                result["scheduledDays"] = null;
            }
            else
            {
                JsonObject dates = new();

                foreach ((string day, bool active) in scheduledDays)
                {
                    dates[day] = active;
                }

                result["scheduledDays"] = dates;
            }
        }

        return result;
    }

    private static int? Int(JsonNode? value)
    {
        return int.TryParse(value?.ToString(), out int number) ? number : null;
    }
}