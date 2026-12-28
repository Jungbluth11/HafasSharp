using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Parse;

/// <summary>Parses an mgate location into the library's location shape.</summary>
public static class Location
{
    /// <summary>Returns the built-in Models.Stop model for this operation.</summary>
    public static Stop Parse(JsonObject raw, HafasProfile? profile = null, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = ParseJson(raw, profile);

        return result.Deserialize<Stop>(StructResult.Options);
    }

    /// <summary>Parses an mgate location into the library's location shape.</summary>
    /// <param name="raw">The raw HAFAS location.</param>
    /// <param name="profile">The provider profile.</param>
    /// <returns>The parsed station, stop, address, or point of interest.</returns>
    public static JsonObject ParseJson(JsonObject raw, HafasProfile? profile = null)
    {
        ArgumentNullException.ThrowIfNull(raw);
        Dictionary<string, string> identifier = ParseIdentifier(raw["lid"]?.GetValue<string>());
        string? externalId = raw["extId"]?.GetValue<string>();
        string? id = string.IsNullOrEmpty(externalId) ? identifier.GetValueOrDefault("L") : externalId;

        if (id is not null)
        {
            id = id.TrimStart('0');
        }

        string? kind = raw["type"]?.GetValue<string>();
        JsonObject result = new() {["type"] = "location", ["id"] = string.IsNullOrEmpty(id) ? null : id};

        JsonObject? coordinate = raw["crd"] as JsonObject;
        double? x = Number(coordinate?["x"]) ?? Number(identifier.GetValueOrDefault("X"));
        double? y = Number(coordinate?["y"]) ?? Number(identifier.GetValueOrDefault("Y"));

        if (x.HasValue && y.HasValue)
        {
            result["latitude"] = y.Value / 1_000_000d;
            result["longitude"] = x.Value / 1_000_000d;
        }

        if (kind == "S")
        {
            string? rawName = raw["name"]?.GetValue<string>();
            string? name = string.IsNullOrEmpty(rawName) ? identifier.GetValueOrDefault("O") : rawName;

            JsonObject? location = result["latitude"] is not null
                ? (JsonObject)result.DeepClone()
                : null;

            string? masterIndex = raw["mMastLocX"]?.ToString();

            bool hasSubStops = (raw["stopLocL"] as JsonArray)?.Any(stopIndex =>
                stopIndex?.ToString() != masterIndex) == true;

            JsonObject station = new()
            {
                ["type"] = JsonTruthiness.IsTruthy(raw["isMainMast"]) || hasSubStops ? "station" : "stop",
                ["id"] = result["id"]?.DeepClone(),
                ["name"] = name,
                ["location"] = location
            };

            if (raw.ContainsKey("meta"))
            {
                station["isMeta"] = JsonTruthiness.IsTruthy(raw["meta"]);
            }

            AddIfoptId(station, raw);

            if (raw["pCls"] is JsonNode productMask && profile is not null &&
                long.TryParse(productMask.ToString(), out long mask))
            {
                JsonObject products = new();

                foreach ((string product, bool enabled) in ProductsBitmask.Parse(profile, mask))
                {
                    products[product] = enabled;
                }

                station["products"] = products;
            }

            return station;
        }

        if (raw.ContainsKey("name"))
        {
            if (kind == "A")
            {
                result["address"] = raw["name"]?.DeepClone();
            }
            else
            {
                result["name"] = raw["name"]?.DeepClone();
            }
        }

        if (kind == "P")
        {
            result["poi"] = true;
        }

        return result;
    }

    private static void AddIfoptId(JsonObject station, JsonObject raw)
    {
        string? ifoptId = null;

        if (raw["globalIdL"] is JsonArray globalIds)
        {
            ifoptId = globalIds.OfType<JsonObject>()
                .FirstOrDefault(id => id["type"]?.ToString() == "A")?["id"]?.ToString();
        }
        else if (raw["gidL"] is JsonArray globalIdStrings)
        {
            string? value = globalIdStrings.Select(item => item?.ToString())
                .FirstOrDefault(item => item?.StartsWith("A×", StringComparison.Ordinal) == true);

            if (value is not null)
            {
                ifoptId = value[2..];
            }
        }

        if (!string.IsNullOrEmpty(ifoptId))
        {
            station["ids"] = new JsonObject {["ifopt"] = ifoptId};
        }
    }

    private static double? Number(JsonNode? node)
    {
        if (node is null)
        {
            return null;
        }

        if (node is JsonValue value && value.TryGetValue(out double number))
        {
            return number;
        }

        return double.TryParse(node.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out number) ? number : null;
    }

    private static Dictionary<string, string> ParseIdentifier(string? identifier)
    {
        Dictionary<string, string> result = new(StringComparer.Ordinal);

        if (identifier is null)
        {
            return result;
        }

        foreach (string part in identifier.Split('@', StringSplitOptions.RemoveEmptyEntries))
        {
            int separator = part.IndexOf('=');

            if (separator > 0)
            {
                string value = part[(separator + 1)..].Replace("+", " ", StringComparison.Ordinal);
                result[part[..separator]] = Uri.UnescapeDataString(value);
            }
        }

        return result;
    }
}