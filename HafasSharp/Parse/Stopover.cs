using System.Text.Json;
using System.Text.Json.Nodes;

namespace HafasSharp.Parse;

/// <summary>Parses arrival and departure information for an intermediate stop.</summary>
public static class Stopover
{
    /// <summary>Returns the built-in Models.Stopover model for this operation.</summary>
    public static Models.Stopover Parse(JsonObject raw, string date, TimeZoneInfo? timeZone = null, JsonArray? locations = null,
        bool includeRemarks = false, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = ParseJson(raw, date, timeZone, locations, includeRemarks);

        return result.Deserialize<Models.Stopover>(StructResult.Options);
    }

    /// <summary>Parses arrival and departure information for an intermediate stop.</summary>
    /// <param name="raw">The raw HAFAS stopover.</param>
    /// <param name="date">The service date in <c>yyyyMMdd</c> format.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="locations">The optional shared location table used to resolve location references.</param>
    /// <param name="includeRemarks">Whether to include parsed remarks.</param>
    /// <returns>The parsed intermediate stop and its timetable data.</returns>
    public static JsonObject ParseJson(JsonObject raw, string date, TimeZoneInfo? timeZone = null, JsonArray? locations = null,
        bool includeRemarks = false)
    {
        TimeZoneInfo zone = timeZone ?? TimeZoneInfo.Utc;

        JourneyWhen arrival = When.Parse(date, Text(raw["aTimeS"]), Text(raw["aTimeR"]), Int(raw["aTZOffset"]),
            Bool(raw["aCncl"]), zone);

        JourneyWhen departure = When.Parse(date, Text(raw["dTimeS"]), Text(raw["dTimeR"]), Int(raw["dTZOffset"]),
            Bool(raw["dCncl"]),
            zone);

        (string? Platform, string? PlannedPlatform, string? PrognosedPlatform) arrivalPlatform = Platform.Parse(
            PlatformText(raw["aPlatfS"]) ?? PlatformText(raw["aPltfS"]),
            PlatformText(raw["aPlatfR"]) ?? PlatformText(raw["aPltfR"]), Bool(raw["aCncl"]));

        (string? Platform, string? PlannedPlatform, string? PrognosedPlatform) departurePlatform = Platform.Parse(
            PlatformText(raw["dPlatfS"]) ?? PlatformText(raw["dPltfS"]),
            PlatformText(raw["dPlatfR"]) ?? PlatformText(raw["dPltfR"]), Bool(raw["dCncl"]));

        JsonObject result = new()
        {
            ["stop"] = ResolveLocation(raw, locations),
            ["arrival"] = Format(arrival.When),
            ["plannedArrival"] = Format(arrival.PlannedWhen),
            ["arrivalDelay"] = arrival.DelaySeconds,
            ["arrivalPlatform"] = arrivalPlatform.Platform,
            ["plannedArrivalPlatform"] = arrivalPlatform.PlannedPlatform,
            ["arrivalPrognosisType"] = Prognosis(Text(raw["aProgType"])),
            ["departure"] = Format(departure.When),
            ["plannedDeparture"] = Format(departure.PlannedWhen),
            ["departureDelay"] = departure.DelaySeconds,
            ["departurePlatform"] = departurePlatform.Platform,
            ["plannedDeparturePlatform"] = departurePlatform.PlannedPlatform,
            ["departurePrognosisType"] = Prognosis(Text(raw["dProgType"]))
        };

        if (arrival.PrognosedWhen.HasValue)
        {
            result["prognosedArrival"] = Format(arrival.PrognosedWhen);
        }

        if (arrivalPlatform.PrognosedPlatform is not null)
        {
            result["prognosedArrivalPlatform"] = arrivalPlatform.PrognosedPlatform;
        }

        if (departure.PrognosedWhen.HasValue)
        {
            result["prognosedDeparture"] = Format(departure.PrognosedWhen);
        }

        if (departurePlatform.PrognosedPlatform is not null)
        {
            result["prognosedDeparturePlatform"] = departurePlatform.PrognosedPlatform;
        }

        if (Bool(raw["aCncl"]) || Bool(raw["dCncl"]))
        {
            result["cancelled"] = true;
        }

        if (JsonTruthiness.IsBooleanFalse(raw["dInS"]) && JsonTruthiness.IsBooleanFalse(raw["aOutS"]))
        {
            result["passBy"] = true;
        }

        if (JsonTruthiness.IsTruthy(raw["isAdd"]))
        {
            result["additional"] = true;
        }

        if (includeRemarks && raw["remarkRefs"] is JsonArray remarkReferences)
        {
            result["remarks"] = FindRemarks.ParsedJson(remarkReferences);
        }

        return result;
    }

    private static bool Bool(JsonNode? value)
    {
        return JsonTruthiness.IsTruthy(value);
    }

    private static string? Format(DateTimeOffset? value)
    {
        return value?.ToString("yyyy-MM-dd'T'HH:mm:sszzz");
    }

    private static int? Int(JsonNode? value)
    {
        return int.TryParse(value?.ToString(), out int number) ? number : null;
    }

    private static string? PlatformText(JsonNode? value)
    {
        string? text = value is JsonObject obj ? Text(obj["txt"]) : Text(value);

        return string.IsNullOrEmpty(text) ? null : text;
    }

    private static string? Prognosis(string? value)
    {
        return value switch {"PROGNOSED" => "prognosed", "CALCULATED" => "calculated", _ => null};
    }

    private static JsonNode? ResolveLocation(JsonObject stop, JsonArray? locations)
    {
        if (stop["location"] is JsonObject location)
        {
            return location.DeepClone();
        }

        if (int.TryParse(stop["locX"]?.ToString(), out int index) && locations is not null && index >= 0 &&
            index < locations.Count && locations[index] is JsonObject raw)
        {
            return raw["type"]?.ToString() is "station" or "stop" or "location" ? raw.DeepClone() : Location.ParseJson(raw);
        }

        return null;
    }

    private static string? Text(JsonNode? value)
    {
        return value?.ToString();
    }
}