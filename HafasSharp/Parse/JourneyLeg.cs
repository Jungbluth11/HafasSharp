using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;
using HafasSharp.P.Db;

namespace HafasSharp.Parse;

/// <summary>Parses an individual leg of a connection.</summary>
public static class JourneyLeg
{
    /// <summary>Returns the built-in Models.Leg model for this operation.</summary>
    public static Leg Parse(JsonObject raw, string date, TimeZoneInfo timeZone, JsonArray? locations = null,
        bool includeStopovers = false, JsonArray? loadFactors = null, bool firstClass = false, bool includeRemarks = false,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result =
            ParseJson(raw, date, timeZone, locations, includeStopovers, loadFactors, firstClass, includeRemarks);

        return result.Deserialize<Leg>(StructResult.Options);
    }

    /// <summary>Parses an individual leg of a connection.</summary>
    /// <param name="raw">The raw HAFAS leg.</param>
    /// <param name="date">The service date in <c>yyyyMMdd</c> format.</param>
    /// <param name="timeZone">The time zone to use, or UTC if omitted.</param>
    /// <param name="locations">The optional shared location table used to resolve location references.</param>
    /// <param name="includeStopovers">Whether to include intermediate stops.</param>
    /// <param name="loadFactors">The optional shared occupancy table.</param>
    /// <param name="firstClass">Whether to use first-class occupancy on profiles that provide class-specific data.</param>
    /// <param name="includeRemarks">Whether to include parsed remarks.</param>
    /// <returns>The parsed leg.</returns>
    public static JsonObject ParseJson(JsonObject raw, string date, TimeZoneInfo timeZone, JsonArray? locations = null,
        bool includeStopovers = false, JsonArray? loadFactors = null, bool firstClass = false, bool includeRemarks = false)
    {
        JsonObject departure = raw["dep"] as JsonObject ?? new JsonObject();
        JsonObject arrival = raw["arr"] as JsonObject ?? new JsonObject();

        if (Text(raw["type"]) == "WALK" && Int(departure["dTZOffset"]) != Int(arrival["aTZOffset"]))
        {
            if (Int(departure["dTZOffset"]) == 0)
            {
                departure["dTZOffset"] = arrival["aTZOffset"]?.DeepClone();
            }

            if (Int(arrival["aTZOffset"]) == 0)
            {
                arrival["aTZOffset"] = departure["dTZOffset"]?.DeepClone();
            }
        }

        JourneyWhen departureWhen = When.Parse(date, Text(departure["dTimeS"]), Text(departure["dTimeR"]),
            Int(departure["dTZOffset"]),
            Bool(departure["dCncl"]), timeZone);

        JourneyWhen arrivalWhen = When.Parse(date, Text(arrival["aTimeS"]), Text(arrival["aTimeR"]), Int(arrival["aTZOffset"]),
            Bool(arrival["aCncl"]), timeZone);

        JsonNode? from = ResolveLocation(departure, locations);
        JsonNode? to = ResolveLocation(arrival, locations);

        JsonObject result = new()
        {
            ["origin"] = from,
            ["destination"] = to,
            ["departure"] = DateText(departureWhen.When),
            ["plannedDeparture"] = DateText(departureWhen.PlannedWhen),
            ["departureDelay"] = departureWhen.DelaySeconds,
            ["arrival"] = DateText(arrivalWhen.When),
            ["plannedArrival"] = DateText(arrivalWhen.PlannedWhen),
            ["arrivalDelay"] = arrivalWhen.DelaySeconds
        };

        if (departureWhen.PrognosedWhen.HasValue)
        {
            result["prognosedDeparture"] = DateText(departureWhen.PrognosedWhen);
        }

        if (arrivalWhen.PrognosedWhen.HasValue)
        {
            result["prognosedArrival"] = DateText(arrivalWhen.PrognosedWhen);
        }

        string? kind = Text(raw["type"]);
        JsonObject? journey = raw["jny"] as JsonObject;

        if (kind is "WALK" or "TRSF" or "DEVI" or "CHKI")
        {
            result["public"] = true;
            result["walking"] = true;
            JsonNode? distance = raw["gis"]?["dist"];
            result["distance"] = distance is not null && JsonTruthiness.IsTruthy(distance) ? distance.DeepClone() : null;

            if (kind is "TRSF" or "DEVI")
            {
                result["transfer"] = true;
            }

            if (kind == "CHKI")
            {
                result["checkin"] = true;
            }
        }
        else if (kind == "JNY" && journey is not null)
        {
            if (journey.ContainsKey("isRchbl"))
            {
                result["reachable"] = Bool(journey["isRchbl"]);
            }

            result["tripId"] = journey["jid"]?.DeepClone();
            result["line"] = JsonTruthiness.IsTruthy(journey["line"]) ? journey["line"]?.DeepClone() : null;
            result["direction"] = JsonTruthiness.IsTruthy(journey["dirTxt"]) ? journey["dirTxt"]?.DeepClone() : null;
            result["arrivalPrognosisType"] = PrognosisType.Parse(Text(arrival["aProgType"]));
            result["departurePrognosisType"] = PrognosisType.Parse(Text(departure["dProgType"]));

            if (journey["polyline"] is JsonNode polyline)
            {
                result["polyline"] = polyline.DeepClone();
            }
            else if (journey["polyG"]?["polyline"] is JsonNode groupedPolyline)
            {
                result["polyline"] = groupedPolyline.DeepClone();
            }
            else if (journey["poly"] is JsonObject rawPolyline)
            {
                result["polyline"] = Polyline.ParseJson(rawPolyline);
            }

            string? loadFactor = JourneyParsing.ParseLoadFactor(
                loadFactors, journey["dTrnCmpSX"]?["tcocX"] as JsonArray, firstClass);

            if (loadFactor is not null)
            {
                result["loadFactor"] = loadFactor;
            }

            AddPlatform(result, "departure", departure, "d", Bool(departure["dCncl"]));
            AddPlatform(result, "arrival", arrival, "a", Bool(arrival["aCncl"]));

            if (includeStopovers && journey["stopL"] is JsonArray stops)
            {
                JsonArray parsedStops = new();

                foreach (JsonObject stop in stops.OfType<JsonObject>())
                {
                    JsonObject parsedStop = Stopover.ParseJson(stop, date, timeZone, locations, includeRemarks);

                    if (parsedStop["passBy"]?.ToString() != "true")
                    {
                        parsedStops.Add(parsedStop);
                    }
                }

                result["stopovers"] = parsedStops;
            }

            if (includeRemarks)
            {
                FindRemarks.ApplyToLeg(result, journey["remarkRefs"] as JsonArray);
            }

            if (journey["pos"] is JsonObject position && Int(position["x"]) is { } x && Int(position["y"]) is { } y)
            {
                result["currentLocation"] = new JsonObject
                {
                    ["type"] = "location", ["latitude"] = y / 1_000_000d, ["longitude"] = x / 1_000_000d
                };
            }

            AddFrequency(result, journey["freq"] as JsonObject, date, timeZone);
        }

        if (Bool(arrival["aCncl"]) || Bool(departure["dCncl"]))
        {
            result["cancelled"] = true;
        }

        if (includeRemarks && raw["gis"]?["remarkRefs"] is JsonArray gisReferences)
        {
            FindRemarks.ApplyToLeg(result, gisReferences);
        }

        return result;
    }

    private static void AddFrequency(JsonObject result, JsonObject? frequency, string date, TimeZoneInfo timeZone)
    {
        if (frequency is null)
        {
            return;
        }

        int? minimum = Int(frequency["minC"]);
        int? maximum = Int(frequency["maxC"]);

        if (JsonTruthiness.IsTruthy(frequency["minC"]) && JsonTruthiness.IsTruthy(frequency["maxC"]))
        {
            JsonObject cycle = new();

            if (JsonTruthiness.IsTruthy(frequency["minC"]) && minimum.HasValue)
            {
                cycle["min"] = minimum.Value * 60;
            }

            if (JsonTruthiness.IsTruthy(frequency["maxC"]) && maximum.HasValue)
            {
                cycle["max"] = maximum.Value * 60;
            }

            if (frequency["numC"] is JsonNode numberOfTrips && JsonTruthiness.IsTruthy(numberOfTrips))
            {
                cycle["nr"] = numberOfTrips.DeepClone();
            }

            result["cycle"] = cycle;
        }

        if (frequency["jnyL"] is not JsonArray alternatives)
        {
            return;
        }

        JsonArray parsedAlternatives = new();

        foreach (JsonObject alternative in alternatives.OfType<JsonObject>())
        {
            JsonObject? firstStop = alternative["stopL"] is JsonArray stops
                ? stops.OfType<JsonObject>().FirstOrDefault()
                : null;

            JourneyWhen when = When.Parse(date, Text(firstStop?["dTimeS"]), Text(firstStop?["dTimeR"]),
                Int(firstStop?["dTZOffset"]), Bool(firstStop?["dCncl"]), timeZone);

            JsonObject parsedAlternative = new()
            {
                ["tripId"] = alternative["jid"]?.DeepClone(),
                ["line"] = EmptyToNull(alternative["line"]),
                ["direction"] = EmptyToNull(alternative["dirTxt"]),
                ["when"] = DateText(when.When),
                ["plannedWhen"] = DateText(when.PlannedWhen),
                ["delay"] = when.DelaySeconds
            };

            if (Bool(firstStop?["dCncl"]))
            {
                parsedAlternative["prognosedWhen"] = DateText(when.PrognosedWhen);
            }

            parsedAlternatives.Add(parsedAlternative);
        }

        result["alternatives"] = parsedAlternatives;
    }

    private static void AddPlatform(JsonObject result, string kind, JsonObject stop, string prefix, bool cancelled)
    {
        string? planned = PlatformText(stop[prefix + "PlatfS"]) ?? PlatformText(stop[prefix + "PltfS"]);
        string? prognosed = PlatformText(stop[prefix + "PlatfR"]) ?? PlatformText(stop[prefix + "PltfR"]);

        (string? Platform, string? PlannedPlatform, string? PrognosedPlatform) parsed =
            Platform.Parse(planned, prognosed, cancelled);

        result[kind + "Platform"] = parsed.Platform;
        result["planned" + char.ToUpperInvariant(kind[0]) + kind[1..] + "Platform"] = parsed.PlannedPlatform;

        if (parsed.PrognosedPlatform is not null)
        {
            result["prognosed" + char.ToUpperInvariant(kind[0]) + kind[1..] + "Platform"] = parsed.PrognosedPlatform;
        }
    }

    private static bool Bool(JsonNode? value)
    {
        return JsonTruthiness.IsTruthy(value);
    }

    private static string? DateText(DateTimeOffset? value)
    {
        return value?.ToString("yyyy-MM-dd'T'HH:mm:sszzz");
    }

    private static JsonNode? EmptyToNull(JsonNode? value)
    {
        return string.IsNullOrEmpty(Text(value)) ? null : value?.DeepClone();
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

    private static JsonNode? ResolveLocation(JsonObject stop, JsonArray? locations)
    {
        if (stop["location"] is JsonObject location)
        {
            return location.DeepClone();
        }

        if (Int(stop["locX"]) is { } index && locations is not null && index >= 0 && index < locations.Count &&
            locations[index] is JsonObject raw)
        {
            return Location.ParseJson(raw);
        }

        return null;
    }

    private static string? Text(JsonNode? value)
    {
        return value?.ToString();
    }
}