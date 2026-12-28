using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Lib;
using HafasSharp.Models;
using HafasSharp.P.Db;
using HafasSharp.P.Nahsh;
using HafasSharp.P.Vbb;

namespace HafasSharp.Parse;

/// <summary>Resolves indexed references using the response's shared tables.</summary>
public static class Common
{
    /// <summary>Returns the built-in Models.CommonData model for this operation.</summary>
    public static CommonData Parse(JsonObject response, HafasProfile profile, bool includePolylines = false,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = ParseJson(response, profile, includePolylines);

        return result.Deserialize<CommonData>(StructResult.Options);
    }

    /// <summary>Reads the shared tables and resolves indexed references in the response in place.</summary>
    /// <param name="response">The service payload containing the shared <c>common</c> tables.</param>
    /// <param name="profile">The provider profile.</param>
    /// <param name="includePolylines">Whether to decode route geometry.</param>
    /// <returns>An object containing the parsed shared tables.</returns>
    public static JsonObject ParseJson(JsonObject response, HafasProfile profile, bool includePolylines = false)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentNullException.ThrowIfNull(profile);
        JsonObject source = response["common"] as JsonObject ?? new JsonObject();
        JsonObject result = new();
        JsonArray operators = ParseList(source["opL"], raw => Operator.ParseJson(raw));
        ResolveIndex(response, "oprX", operators, "operator");
        JsonArray icons = ParseList(source["icoL"], raw => Icon.ParseJson(raw));
        ResolveIndex(response, "icoX", icons, "icon");
        JsonArray lines = ParseList(source["prodL"], raw => Line.ParseJson(raw, profile));
        ResolveIndex(response, "prodX", lines, "line");
        ResolveIndexArray(response, "pRefL", lines, "lines");

        JsonArray hints = ParseList(source["remL"], raw => profile.IsDbProfile
            ? HintParsing.ParseJson(raw)
            : Hint.ParseJson(raw));

        ResolveIndex(response, "remX", hints, "hint");
        ResolveIndexArray(response, "rRefL", hints, "hints");
        ResolveIndexArray(response, "remL", hints, "hints");
        JsonArray locations = ParseList(source["locL"], raw => ParseLocation(raw, profile));
        AddLocationMasterStations(source["locL"] as JsonArray, locations);
        ResolveIndex(response, "locX", locations, "location");
        ResolveIndex(response, "fLocX", locations, "fromLocation");
        ResolveIndex(response, "tLocX", locations, "toLocation");
        ResolveLocationLists(response, "fLocX", locations, "fromLocations");
        ResolveLocationLists(response, "tLocX", locations, "toLocations");
        JsonArray warnings = ParseList(source["himL"], raw => Warning.ParseJson(raw, profile, response));
        ResolveIndex(response, "himX", warnings, "warning");
        ResolveRemarkReferences(response, hints, warnings);
        JsonArray polylines = includePolylines ? ParsePolylines(source["polyL"]) : new();

        if (includePolylines)
        {
            ResolvePolylineReferences(response, polylines);
        }

        result["operators"] = operators;
        result["icons"] = icons;
        result["lines"] = lines;
        result["hints"] = hints;
        result["locations"] = locations;
        result["warnings"] = warnings;
        result["polylines"] = polylines;

        return result;
    }

    private static void AddLocationMasterStations(JsonArray? rawLocations, JsonArray parsedLocations)
    {
        if (rawLocations is null)
        {
            return;
        }

        for (int index = 0; index < rawLocations.Count && index < parsedLocations.Count; index++)
        {
            if (rawLocations[index] is not JsonObject raw || parsedLocations[index] is not JsonObject parsed ||
                parsed["type"]?.ToString() is not ("stop" or "station"))
            {
                continue;
            }

            bool hasMaster = int.TryParse(raw["mMastLocX"]?.ToString(), out int masterIndex);

            bool hasSubStops = raw["stopLocL"] is JsonArray stopIndexes && stopIndexes.Any(stopIndex =>
                int.TryParse(stopIndex?.ToString(), out int stopNumber) && stopNumber != (hasMaster ? masterIndex : -1) &&
                stopNumber >= 0 && stopNumber < parsedLocations.Count && parsedLocations[stopNumber] is JsonObject);

            parsed["type"] = JsonTruthiness.IsTruthy(raw["isMainMast"]) || hasSubStops ? "station" : "stop";

            if (hasMaster &&
                masterIndex >= 0 && masterIndex < parsedLocations.Count && parsedLocations[masterIndex] is JsonObject master &&
                master["type"]?.ToString() is "stop" or "station")
            {
                JsonObject station = (JsonObject)master.DeepClone();
                station["type"] = "station";
                parsed["station"] = station;
            }
        }
    }

    private static JsonArray ParseList(JsonNode? value, Func<JsonObject, JsonNode?> parser)
    {
        JsonArray result = new();

        if (value is not JsonArray array)
        {
            return result;
        }

        foreach (JsonObject item in array.OfType<JsonObject>())
        {
            JsonNode? parsed = parser(item);

            if (parsed is not null)
            {
                result.Add(parsed.DeepClone());
            }
            else
            {
                result.Add(null);
            }
        }

        return result;
    }

    private static JsonObject ParseLocation(JsonObject raw, HafasProfile profile)
    {
        JsonObject parsed = Location.ParseJson(raw, profile);
        LocationHints.AddTo(parsed, raw);

        if (profile.IsDbProfile)
        {
            LocationParsing.AddDetails(parsed, raw);
        }

        if (profile.ProviderName is "bvg" or "vbb")
        {
            ParseLocDhid.ParseAndAddLocationDhid(parsed, raw);
        }

        if (profile.ProviderName == "nahsh")
        {
            Parsing.FixLocation(parsed);
        }

        if (profile.ProviderName == "pkp")
        {
            P.Pkp.Parsing.FixLocation(parsed);
        }

        return profile.ProviderName == "oebb" ? P.Oebb.Parsing.FixWeirdPoiJson(parsed) : parsed;
    }

    private static JsonArray ParsePolylines(JsonNode? value)
    {
        JsonArray result = new();

        if (value is not JsonArray array)
        {
            return result;
        }

        foreach (JsonObject raw in array.OfType<JsonObject>())
        {
            result.Add(Polyline.ParseJson(raw)?.DeepClone());
        }

        return result;
    }

    private static void ResolveIndex(JsonNode root, string sourceKey, JsonArray table, string targetKey)
    {
        foreach ((JsonNode? value, JsonObject parent) in FindInTree.Find(root, sourceKey))
        {
            if (!TryIndex(value, table.Count, out int index))
            {
                continue;
            }

            parent[targetKey] = table[index]?.DeepClone();
        }
    }

    private static void ResolveIndexArray(JsonNode root, string sourceKey, JsonArray table, string targetKey)
    {
        foreach ((JsonNode? value, JsonObject parent) in FindInTree.Find(root, sourceKey))
        {
            if (value is not JsonArray indexes)
            {
                continue;
            }

            JsonArray parsed = new();

            foreach (JsonNode? item in indexes)
            {
                if (TryIndex(item, table.Count, out int index) && table[index] is JsonObject entry)
                {
                    parsed.Add(entry.DeepClone());
                }
            }

            parent[targetKey] = parsed;
        }
    }

    private static void ResolveLocationLists(JsonNode root, string sourceKey, JsonArray locations, string targetKey)
    {
        foreach ((JsonNode? value, JsonObject parent) in FindInTree.Find(root, sourceKey))
        {
            if (value is not JsonArray indexes)
            {
                continue;
            }

            JsonArray parsed = new();

            foreach (JsonNode? item in indexes)
            {
                if (TryIndex(item, locations.Count, out int index) && locations[index] is JsonObject location)
                {
                    parsed.Add(location.DeepClone());
                }
                else
                {
                    parsed.Add(null);
                }
            }

            parent[targetKey] = parsed;
        }
    }

    private static void ResolvePolylineReferences(JsonNode root, JsonArray polylines)
    {
        foreach ((JsonNode? value, JsonObject parent) in FindInTree.Find(root, "polyXL"))
        {
            if (value is not JsonArray indexes)
            {
                continue;
            }

            foreach (JsonNode? item in indexes)
            {
                if (!TryIndex(item, polylines.Count, out int index) || polylines[index] is not JsonObject polyline)
                {
                    continue;
                }

                parent["polyline"] = polyline.DeepClone();

                break;
            }
        }
    }

    private static void ResolveRemarkReferences(JsonNode root, JsonArray hints, JsonArray warnings)
    {
        foreach ((JsonNode? value, JsonObject parent) in FindInTree.Find(root, "msgL"))
        {
            if (value is not JsonArray references)
            {
                continue;
            }

            JsonArray parsed = new();

            foreach (JsonObject reference in references.OfType<JsonObject>())
            {
                string? type = reference["type"]?.ToString();

                if (type is not ("REM" or "HIM"))
                {
                    continue;
                }

                bool isWarning = type == "HIM";
                JsonArray table = isWarning ? warnings : hints;
                string key = isWarning ? "himX" : "remX";

                if (!TryIndex(reference[key], table.Count, out int index) || table[index] is not JsonObject remark)
                {
                    continue;
                }

                JsonObject resolved = (JsonObject)reference.DeepClone();
                resolved[isWarning ? "warning" : "hint"] = remark.DeepClone();
                resolved.Remove(key);
                resolved.Remove("type");
                parsed.Add(resolved);
            }

            parent["remarkRefs"] = parsed;
        }
    }

    private static bool TryIndex(JsonNode? value, int length, out int index)
    {
        return int.TryParse(value?.ToString(), out index) && index >= 0 && index < length;
    }
}