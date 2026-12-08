using System.Text.Json.Nodes;

namespace HafasSharp.Parse;

/// <summary>Parses a nearby location and retains its distance when present.</summary>
public static class Nearby
{
    /// <summary>Parses a nearby location and retains its distance when present.</summary>
    /// <param name="raw">The raw HAFAS nearby location.</param>
    /// <returns>The parsed location with its distance when supplied by the provider.</returns>
    public static JsonObject Parse(JsonObject raw)
    {
        ArgumentNullException.ThrowIfNull(raw);
        JsonObject location = Location.Parse(raw);

        if (raw["dist"] is JsonNode distance)
        {
            location["distance"] = distance.DeepClone();
        }

        return location;
    }
}