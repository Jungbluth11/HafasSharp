using System.Text.Json;
using System.Text.Json.Nodes;

namespace HafasSharp.Parse;

/// <summary>Parses vehicle movement data returned by a radar query.</summary>
public static class Movement
{
    /// <summary>Returns the built-in Models.Movement model for this operation.</summary>
    public static Models.Movement Parse(JsonObject raw, TimeZoneInfo? timeZone = null, JsonArray? locations = null,
        bool polylines = false, bool includeRemarks = false, bool includeLinesOfStops = false,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = ParseJson(raw, timeZone, locations, polylines, includeRemarks, includeLinesOfStops);

        return result.Deserialize<Models.Movement>(StructResult.Options);
    }

    /// <summary>Parses vehicle movement data returned by a radar query.</summary>
    /// <param name="raw">The raw HAFAS vehicle movement.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="locations">The optional shared location table used to resolve location references.</param>
    /// <param name="polylines">Whether to include route geometry.</param>
    /// <param name="includeRemarks">Whether to include parsed remarks.</param>
    /// <param name="includeLinesOfStops">Whether to include lines serving parsed stops.</param>
    /// <returns>The parsed vehicle movement.</returns>
    public static JsonObject ParseJson(JsonObject raw, TimeZoneInfo? timeZone = null, JsonArray? locations = null,
        bool polylines = false, bool includeRemarks = false, bool includeLinesOfStops = false)
    {
        ArgumentNullException.ThrowIfNull(raw);

        JsonObject result = new()
        {
            ["direction"] = JsonTruthiness.IsTruthy(raw["dirTxt"]) ? raw["dirTxt"]?.DeepClone() : null,
            ["tripId"] = JsonTruthiness.IsTruthy(raw["jid"]) ? raw["jid"]?.DeepClone() : null,
            ["line"] = JsonTruthiness.IsTruthy(raw["line"]) ? raw["line"]?.DeepClone() : null,
            ["location"] = ParsePosition(raw["pos"] as JsonObject),
            ["nextStopovers"] = new JsonArray(),
            ["frames"] = new JsonArray()
        };

        if (raw["date"] is JsonNode date && raw["stopL"] is JsonArray stops)
        {
            JsonArray nextStops = new();

            foreach (JsonObject stop in stops.OfType<JsonObject>())
            {
                JsonObject stopData = (JsonObject)stop.DeepClone();

                if (stopData["location"] is null && int.TryParse(stopData["locX"]?.ToString(), out int index) &&
                    locations is not null && index >= 0 && index < locations.Count && locations[index] is JsonObject rawStop)
                {
                    JsonObject parsedLocation = Location.ParseJson(rawStop);

                    if (includeLinesOfStops && rawStop["lines"] is JsonArray lines)
                    {
                        parsedLocation["lines"] = lines.DeepClone();
                    }

                    stopData["location"] = parsedLocation;
                }

                if (stopData["location"] is JsonObject)
                {
                    nextStops.Add(Stopover.ParseJson(stopData, date.ToString(), timeZone, locations, includeRemarks));
                }
            }

            result["nextStopovers"] = nextStops;
        }

        if (raw["ani"] is JsonObject animation)
        {
            if (animation["mSec"] is JsonArray milliseconds)
            {
                JsonArray frames = new();

                for (int index = 0; index < milliseconds.Count; index++)
                {
                    frames.Add(new JsonObject
                    {
                        ["origin"] = ArrayItem(animation["fromLocations"], index)?.DeepClone(),
                        ["destination"] = ArrayItem(animation["toLocations"], index)?.DeepClone(),
                        ["t"] = milliseconds[index]?.DeepClone()
                    });
                }

                result["frames"] = frames;
            }

            if (polylines && animation["poly"] is JsonObject poly && poly["crdEncYX"] is JsonNode encoded)
            {
                result["polyline"] = Polyline.ParseJson(encoded.ToString());
            }
            else if (polylines && animation["polyline"] is JsonNode polyline)
            {
                result["polyline"] = polyline.DeepClone();
            }
        }

        return result;
    }

    private static JsonNode? ArrayItem(JsonNode? node, int index)
    {
        return node is JsonArray array && index >= 0 && index < array.Count ? array[index] : null;
    }

    private static JsonObject? ParsePosition(JsonObject? position)
    {
        if (position is null || !double.TryParse(position["x"]?.ToString(), out double x) ||
            !double.TryParse(position["y"]?.ToString(), out double y))
        {
            return null;
        }

        return new() {["type"] = "location", ["latitude"] = y / 1_000_000d, ["longitude"] = x / 1_000_000d};
    }
}