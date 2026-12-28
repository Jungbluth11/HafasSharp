using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using HafasSharp.Lib;
using HafasSharp.Models;

namespace HafasSharp.Parse;

/// <summary>Parses a service warning, including any available references.</summary>
public static class Warning
{
    /// <summary>Returns the built-in Models.Remark model for this operation.</summary>
    public static Remark Parse(JsonObject raw, HafasProfile profile, JsonObject? response = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = ParseJson(raw, profile, response);

        return result.Deserialize<Remark>(StructResult.Options);
    }

    /// <summary>Parses a service warning, including any available references.</summary>
    /// <param name="raw">The raw HAFAS warning.</param>
    /// <param name="profile">The provider profile.</param>
    /// <param name="response">The full service response, when available.</param>
    /// <returns>The parsed service warning.</returns>
    public static JsonObject ParseJson(JsonObject raw, HafasProfile profile, JsonObject? response = null)
    {
        ArgumentNullException.ThrowIfNull(raw);
        ArgumentNullException.ThrowIfNull(profile);

        JsonNode? icon = raw["icon"] is JsonObject parsedIcon
            ? parsedIcon.DeepClone()
            : Icon.ParseJson(raw["icon"] as JsonObject);

        JsonObject result = new()
        {
            ["id"] = JsonTruthiness.IsTruthy(raw["hid"]) ? raw["hid"]?.DeepClone() : null,
            ["type"] = icon?["type"]?.ToString() == "HimWarn" ? "status" : "warning",
            ["summary"] = NormalizeText(raw["head"]),
            ["text"] = NormalizeText(raw["text"]),
            ["icon"] = icon,
            ["priority"] = raw["prio"]?.DeepClone()
        };

        if (TryLong(raw["prod"], out long productMask))
        {
            IReadOnlyDictionary<string, bool> productsByMask = ProductsBitmask.Parse(profile, productMask);
            JsonObject parsedProducts = new();

            foreach ((string id, bool enabled) in productsByMask)
            {
                parsedProducts[id] = enabled;
            }

            result["products"] = parsedProducts;
        }

        if (raw.ContainsKey("comp"))
        {
            result["company"] = JsonTruthiness.IsTruthy(raw["comp"]) ? raw["comp"]?.DeepClone() : null;
        }

        if (raw.ContainsKey("cat"))
        {
            result["category"] = raw["cat"]?.DeepClone();
        }

        JsonObject? common = response?["common"] as JsonObject;

        if (raw["catRefL"] is JsonArray categoryRefs && common?["himMsgCatL"] is JsonArray categories)
        {
            JsonArray parsedCategories = new();

            foreach (JsonNode? reference in categoryRefs)
            {
                if (TryIndex(reference, categories.Count, out int index) && categories[index] is JsonObject category)
                {
                    parsedCategories.Add(category["id"]?.DeepClone());
                }
            }

            result["categories"] = parsedCategories;
        }

        if (raw["edgeRefL"] is JsonArray edgeRefs && common?["himMsgEdgeL"] is JsonArray edges)
        {
            JsonArray parsedEdges = new();

            foreach (JsonNode? reference in edgeRefs)
            {
                if (TryIndex(reference, edges.Count, out int index) && edges[index] is JsonObject edge)
                {
                    parsedEdges.Add(ParseEdge(edge));
                }
            }

            result["edges"] = parsedEdges;
        }

        if (raw["eventRefL"] is JsonArray eventRefs && common?["himMsgEventL"] is JsonArray events)
        {
            JsonArray parsedEvents = new();

            foreach (JsonNode? reference in eventRefs)
            {
                if (TryIndex(reference, events.Count, out int index) && events[index] is JsonObject item)
                {
                    parsedEvents.Add(ParseEvent(item, profile));
                }
            }

            result["events"] = parsedEvents;
        }

        if (raw["affProdRefL"] is JsonArray affectedRefs && common?["prodL"] is JsonArray products)
        {
            JsonArray affectedLines = new();

            foreach (JsonNode? reference in affectedRefs)
            {
                if (TryIndex(reference, products.Count, out int index) && products[index] is JsonObject product &&
                    Line.ParseJson(product, profile) is { } line)
                {
                    affectedLines.Add(line);
                }
            }

            result["affectedLines"] = affectedLines;
        }

        if (raw["fromLocations"] is JsonArray fromLocations)
        {
            result["fromStops"] = fromLocations.DeepClone();
        }

        if (raw["toLocations"] is JsonArray toLocations)
        {
            result["toStops"] = toLocations.DeepClone();
        }

        AddDateTime(result, raw, "sDate", "sTime", "validFrom", profile);
        AddDateTime(result, raw, "eDate", "eTime", "validUntil", profile);
        AddDateTime(result, raw, "lModDate", "lModTime", "modified", profile);

        return result;
    }

    private static void AddDateTime(JsonObject target, JsonObject raw, string dateKey, string timeKey,
        string targetKey, HafasProfile profile)
    {
        if (raw[dateKey] is not JsonNode date || raw[timeKey] is not JsonNode time ||
            !JsonTruthiness.IsTruthy(date) || !JsonTruthiness.IsTruthy(time))
        {
            return;
        }

        TimeZoneInfo zone = LuxonTimezones.For(profile);
        target[targetKey] = DateTimeParser.Parse(date.ToString(), time.ToString(), zone).ToString("yyyy-MM-dd'T'HH:mm:sszzz");
    }

    private static JsonNode? CloneTruthy(JsonNode? value)
    {
        return JsonTruthiness.IsTruthy(value) ? value?.DeepClone() : null;
    }

    private static string? EventTime(JsonObject raw, string dateKey, string timeKey, TimeZoneInfo zone)
    {
        string? date = raw[dateKey]?.ToString();
        string? time = raw[timeKey]?.ToString();

        if (string.IsNullOrEmpty(date))
        {
            return null;
        }

        return DateTimeParser.Parse(date, string.IsNullOrEmpty(time) ? "000000" : time, zone)
            .ToString("yyyy-MM-dd'T'HH:mm:sszzz");
    }

    private static JsonNode? FirstLocation(JsonNode? value)
    {
        return value is JsonArray locations && locations.Count > 0 ? CloneTruthy(locations[0]) : null;
    }

    private static string? NormalizeText(JsonNode? value)
    {
        if (!JsonTruthiness.IsTruthy(value))
        {
            return null;
        }

        return Regex.Replace(value!.ToString(), "<br\\s*/?>", "\n", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static JsonObject ParseEdge(JsonObject raw)
    {
        JsonObject result = (JsonObject)raw.DeepClone();

        foreach (string key in new[] {"icoX", "fLocX", "fromLocation", "tLocX", "toLocation"})
        {
            result.Remove(key);
        }

        result["icon"] = JsonTruthiness.IsTruthy(raw["icon"]) ? raw["icon"]?.DeepClone() : null;
        result["fromLocation"] = FirstLocation(raw["fromLocations"]) ?? CloneTruthy(raw["fromLocation"]);
        result["toLocation"] = FirstLocation(raw["toLocations"]) ?? CloneTruthy(raw["toLocation"]);

        return result;
    }

    private static JsonObject ParseEvent(JsonObject raw, HafasProfile profile)
    {
        TimeZoneInfo zone = LuxonTimezones.For(profile);

        return new()
        {
            ["fromLocation"] = FirstLocation(raw["fromLocations"]) ?? CloneTruthy(raw["fromLocation"]),
            ["toLocation"] = FirstLocation(raw["toLocations"]) ?? CloneTruthy(raw["toLocation"]),
            ["start"] = EventTime(raw, "fDate", "fTime", zone),
            ["end"] = EventTime(raw, "tDate", "tTime", zone),
            ["sections"] = raw["sectionNums"]?.DeepClone() ?? new JsonArray()
        };
    }

    private static bool TryIndex(JsonNode? value, int length, out int index)
    {
        return int.TryParse(value?.ToString(), out index) && index >= 0 && index < length;
    }

    private static bool TryLong(JsonNode? value, out long number)
    {
        return long.TryParse(value?.ToString(), out number);
    }
}