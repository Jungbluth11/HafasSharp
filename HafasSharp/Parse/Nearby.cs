using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Parse;

/// <summary>Parses a nearby location and retains its distance when present.</summary>
public static class Nearby
{
    /// <summary>Returns the built-in Models.Stop model for this operation.</summary>
    public static Stop Parse(JsonObject raw, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = ParseJson(raw);

        return result.Deserialize<Stop>(StructResult.Options);
    }

    /// <summary>Parses a nearby location and retains its distance when present.</summary>
    /// <param name="raw">The raw HAFAS nearby location.</param>
    /// <returns>The parsed location with its distance when supplied by the provider.</returns>
    public static JsonObject ParseJson(JsonObject raw)
    {
        ArgumentNullException.ThrowIfNull(raw);
        JsonObject location = Location.ParseJson(raw);

        if (raw["dist"] is JsonNode distance)
        {
            location["distance"] = distance.DeepClone();
        }

        return location;
    }
}