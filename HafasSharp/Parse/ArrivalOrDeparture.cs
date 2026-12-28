using System.Text.Json.Nodes;

namespace HafasSharp.Parse;

internal static class ArrivalOrDeparture
{
    public static JsonObject Parse(JsonObject raw, bool departure, TimeZoneInfo timeZone, bool includeRemarks = false,
        bool includeStopovers = false, JsonArray? locations = null, bool includeSubStops = true,
        bool includeEntrances = true, bool includeLinesOfStops = false)
    {
        string prefix = departure ? "d" : "a";
        JsonObject stop = raw["stbStop"] as JsonObject ?? new JsonObject();
        string? plannedTime = Text(stop[prefix + "TimeS"]);
        string? prognosedTime = Text(stop[prefix + "TimeR"]);
        bool cancelled = Boolean(stop[prefix + "Cncl"]);
        int? parsedOffset = Integer(stop[prefix + "TZOffset"]);
        int? offset = parsedOffset == 0 ? null : parsedOffset;

        JourneyWhen when = When.Parse(Text(raw["date"]) ?? throw new FormatException("Station board item has no date."),
            plannedTime, prognosedTime, offset, cancelled, timeZone);

        string? plannedPlatform = PlatformText(stop[prefix + "PlatfS"]) ?? PlatformText(stop[prefix + "PltfS"]);
        string? prognosedPlatform = PlatformText(stop[prefix + "PlatfR"]) ?? PlatformText(stop[prefix + "PltfR"]);

        (string? Platform, string? PlannedPlatform, string? PrognosedPlatform) platform =
            Platform.Parse(plannedPlatform, prognosedPlatform, cancelled);

        JsonObject? product = raw["prodL"] is JsonArray products ? products.OfType<JsonObject>().FirstOrDefault() : null;
        JsonNode? origin = departure ? null : ResolveProductLocation(product, "fromLocation", "fLocX", locations);
        JsonNode? destination = departure ? ResolveProductLocation(product, "toLocation", "tLocX", locations) : null;

        JsonObject result = new()
        {
            ["tripId"] = raw["jid"]?.DeepClone(),
            ["stop"] = stop["location"]?.DeepClone(),
            ["when"] = Format(when.When),
            ["plannedWhen"] = Format(when.PlannedWhen),
            ["delay"] = when.DelaySeconds,
            ["platform"] = platform.Platform,
            ["plannedPlatform"] = platform.PlannedPlatform,
            ["prognosisType"] = PrognosisType(Text(stop[prefix + "ProgType"])),
            ["direction"] = departure && JsonTruthiness.IsTruthy(raw["dirTxt"]) ? raw["dirTxt"]?.DeepClone() : null,
            ["provenance"] = !departure && JsonTruthiness.IsTruthy(raw["dirTxt"]) ? raw["dirTxt"]?.DeepClone() : null,
            ["line"] = JsonTruthiness.IsTruthy(raw["line"]) ? raw["line"]?.DeepClone() : null,
            ["remarks"] = includeRemarks ? CollectRemarks(raw, stop) : new(),
            ["origin"] = origin?.DeepClone(),
            ["destination"] = destination?.DeepClone()
        };

        if (cancelled)
        {
            result["prognosedWhen"] = Format(when.PrognosedWhen);
        }

        if (cancelled)
        {
            result["prognosedPlatform"] = platform.PrognosedPlatform;
        }

        if (cancelled)
        {
            result["cancelled"] = true;
        }

        if (includeStopovers && raw["stopL"] is JsonArray stopList)
        {
            JsonArray stopovers = new();

            foreach (JsonObject stopover in stopList.OfType<JsonObject>())
            {
                JsonObject parsed = Stopover.ParseJson(stopover, Text(raw["date"])!, timeZone, locations, includeRemarks);

                if (parsed["passBy"]?.ToString() != "true")
                {
                    stopovers.Add(parsed);
                }
            }

            result[departure ? "nextStopovers" : "previousStopovers"] = stopovers;
        }

        JsonObject? position = raw["pos"] as JsonObject;

        if (position is not null && Integer(position["x"]) is { } x && Integer(position["y"]) is { } y)
        {
            result["currentTripPosition"] = new JsonObject
            {
                ["type"] = "location", ["latitude"] = y / 1_000_000d, ["longitude"] = x / 1_000_000d
            };
        }

        return result;
    }

    private static bool Boolean(JsonNode? value)
    {
        return JsonTruthiness.IsTruthy(value);
    }

    private static JsonArray CollectRemarks(JsonObject item, JsonObject stop)
    {
        JsonArray result = new();

        foreach (JsonArray? reference in new[] {item["remarkRefs"] as JsonArray, stop["remarkRefs"] as JsonArray})
        foreach (JsonNode? remark in FindRemarks.ParsedJson(reference))
        {
            result.Add(remark?.DeepClone());
        }

        foreach (JsonArray? hints in new[] {item["hints"] as JsonArray, stop["hints"] as JsonArray})
        {
            if (hints is not null)
            {
                foreach (JsonNode? hint in hints)
                {
                    if (hint is not null)
                    {
                        result.Add(hint.DeepClone());
                    }
                }
            }
        }

        return result;
    }

    private static string? Format(DateTimeOffset? value)
    {
        return value?.ToString("yyyy-MM-dd'T'HH:mm:sszzz");
    }

    private static int? Integer(JsonNode? value)
    {
        return int.TryParse(value?.ToString(), out int number) ? number : null;
    }

    private static string? PlatformText(JsonNode? value)
    {
        string? text = value is JsonObject obj ? Text(obj["txt"]) : Text(value);

        return string.IsNullOrEmpty(text) ? null : text;
    }

    private static string? PrognosisType(string? type)
    {
        return type switch
        {
            "PROGNOSED" => "prognosed", "CALCULATED" => "calculated", _ => null
        };
    }

    private static JsonNode? ResolveProductLocation(JsonObject? product, string locationKey, string indexKey,
        JsonArray? locations)
    {
        if (product?[locationKey] is JsonObject resolved)
        {
            return resolved;
        }

        if (int.TryParse(product?[indexKey]?.ToString(), out int index) && locations is not null &&
            index >= 0 && index < locations.Count && locations[index] is JsonObject location)
        {
            return location;
        }

        return null;
    }

    private static string? Text(JsonNode? value)
    {
        return value?.ToString();
    }
}