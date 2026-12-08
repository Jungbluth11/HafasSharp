using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace HafasSharp.P.Bvg;

/// <summary>Normalizes BVG line names and occupancy information.</summary>
public static partial class Parsing
{
    [GeneratedRegex("^ringbahn s\\s?41$", RegexOptions.IgnoreCase)]
    private static partial Regex Ringbahn41Regex();

    [GeneratedRegex("^ringbahn s\\s?42$", RegexOptions.IgnoreCase)]
    private static partial Regex Ringbahn42Regex();

    private static readonly IReadOnlyDictionary<string, string> JourneyOccupancyCodes =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["text.occup.jny.max.11"] = "low", ["text.occup.jny.max.12"] = "medium", ["text.occup.jny.max.13"] = "high"
        };

    private static readonly IReadOnlyDictionary<string, string> StopOccupancyCodes =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["text.occup.loc.max.11"] = "low", ["text.occup.loc.max.12"] = "medium", ["text.occup.loc.max.13"] = "high"
        };

    /// <summary>Adds BVG journey occupancy from parsed hints in place.</summary>
    /// <param name="parsed">The parsed JSON object to update.</param>
    public static void AddJourneyOccupancy(JsonObject parsed)
    {
        AddOccupancy(parsed, JourneyOccupancyCodes);
    }

    /// <summary>Adds BVG stop occupancy from parsed hints in place.</summary>
    /// <param name="parsed">The parsed JSON object to update.</param>
    public static void AddStopOccupancy(JsonObject parsed)
    {
        AddOccupancy(parsed, StopOccupancyCodes);
    }

    /// <summary>Applies BVG-specific parsing to the legs and stops of a journey.</summary>
    /// <param name="journey">The parsed journey to update.</param>
    public static void ApplyJourneyHooks(JsonObject journey)
    {
        if (journey["legs"] is not JsonArray legs)
        {
            return;
        }

        foreach (JsonObject leg in legs.OfType<JsonObject>())
        {
            if (leg["tripId"] is not null)
            {
                AddJourneyOccupancy(leg);
            }

            if (leg["stopovers"] is not JsonArray stops)
            {
                continue;
            }

            foreach (JsonObject stop in stops.OfType<JsonObject>())
            {
                AddStopOccupancy(stop);
            }
        }
    }

    /// <summary>Applies BVG-specific parsing to a trip and its stopovers.</summary>
    /// <param name="trip">The parsed trip to update.</param>
    public static void ApplyTripHooks(JsonObject trip)
    {
        ArgumentNullException.ThrowIfNull(trip);
        AddJourneyOccupancy(trip);

        if (trip["stopovers"] is not JsonArray stops)
        {
            return;
        }

        foreach (JsonObject stop in stops.OfType<JsonObject>())
        {
            AddStopOccupancy(stop);
        }
    }

    /// <summary>Normalizes a BVG Ringbahn line name in place.</summary>
    /// <param name="parsed">The parsed JSON object to update.</param>
    /// <param name="departure">Whether the record represents a departure.</param>
    public static void RenameRingbahn(JsonObject parsed, bool departure)
    {
        if (parsed["line"]?["product"]?.ToString() != "suburban")
        {
            return;
        }

        string property = departure ? "direction" : "provenance";
        string? direction = parsed[property]?.ToString()?.Trim();

        if (direction is null)
        {
            return;
        }

        if (Ringbahn41Regex().IsMatch(direction))
        {
            parsed[property] = "Ringbahn S41 ⟳";
        }
        else if (Ringbahn42Regex().IsMatch(direction))
        {
            parsed[property] = "Ringbahn S42 ⟲";
        }
    }

    private static void AddOccupancy(JsonObject parsed, IReadOnlyDictionary<string, string> codes)
    {
        if (parsed["remarks"] is not JsonArray remarks)
        {
            return;
        }

        for (int index = 0; index < remarks.Count; index++)
        {
            if (remarks[index] is not JsonObject remark ||
                !codes.TryGetValue(remark["code"]?.ToString() ?? "", out string? occupancy))
            {
                continue;
            }

            parsed["occupancy"] = occupancy;
            remarks.RemoveAt(index);

            return;
        }
    }
}