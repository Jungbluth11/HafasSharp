using System.Text.Json.Nodes;

namespace HafasSharp.P.Nahsh;

/// <summary>Normalizes Nah.SH locations.</summary>
public static class Parsing
{
    /// <summary>Normalizes Nah.SH location IDs and removes empty line information in place.</summary>
    /// <param name="parsedLocation">The parsed location to update.</param>
    public static void FixLocation(JsonObject parsedLocation)
    {
        ArgumentNullException.ThrowIfNull(parsedLocation);

        if (parsedLocation["lines"] is JsonArray rawLines)
        {
            JsonArray filteredLines = new();

            foreach (JsonObject line in rawLines.OfType<JsonObject>())
            {
                if (!string.IsNullOrWhiteSpace(line["id"]?.ToString()) &&
                    !string.IsNullOrWhiteSpace(line["name"]?.ToString()))
                {
                    filteredLines.Add(line.DeepClone());
                }
            }

            parsedLocation["lines"] = filteredLines;
        }

        if (parsedLocation["id"] is JsonValue idNode && idNode.TryGetValue<string>(out string? id) && id.Length > 0)
        {
            parsedLocation["id"] = id.TrimStart('0');
        }
    }
}