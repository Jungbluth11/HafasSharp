using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.P.Oebb;

/// <summary>Normalizes ÖBB locations.</summary>
public static class Parsing
{
    /// <summary>Returns the built-in Stop model for this operation.</summary>
    public static Stop FixWeirdPoi(JsonObject parsedLocation, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FixWeirdPoiJson(parsedLocation);

        return result.Deserialize<Stop>(StructResult.Options);
    }

    /// <summary>Repairs the representation of ÖBB points of interest.</summary>
    /// <param name="parsedLocation">The parsed location to update.</param>
    /// <returns>The resulting parsed location.</returns>
    public static JsonObject FixWeirdPoiJson(JsonObject parsedLocation)
    {
        ArgumentNullException.ThrowIfNull(parsedLocation);
        string? type = parsedLocation["type"]?.ToString();
        string? id = parsedLocation["id"]?.ToString();

        if (type is not ("station" or "stop") || parsedLocation["products"] is not null ||
            parsedLocation["productsBitmask"] is not null ||
            string.IsNullOrWhiteSpace(parsedLocation["name"]?.ToString()) || id is null || id.Length == 7)
        {
            return parsedLocation;
        }

        JsonObject result = new()
        {
            ["type"] = "location", ["id"] = id, ["poi"] = true, ["name"] = parsedLocation["name"]?.DeepClone()
        };

        if (parsedLocation["location"] is JsonObject location)
        {
            if (location["latitude"] is JsonNode latitude)
            {
                result["latitude"] = latitude.DeepClone();
            }

            if (location["longitude"] is JsonNode longitude)
            {
                result["longitude"] = longitude.DeepClone();
            }
        }

        return result;
    }
}