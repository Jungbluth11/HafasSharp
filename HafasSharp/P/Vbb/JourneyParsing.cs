using System.Text.Json.Nodes;

namespace HafasSharp.P.Vbb;

/// <summary>Parses Vbb fare information.</summary>
public static class JourneyParsing
{
    /// <summary>Adds fare data from the raw provider journey to the parsed journey in place.</summary>
    /// <param name="parsedJourney">The parsed journey to update.</param>
    /// <param name="rawJourney">The raw provider journey record.</param>
    public static void AddTickets(JsonObject parsedJourney, JsonObject rawJourney)
    {
        ArgumentNullException.ThrowIfNull(parsedJourney);
        ArgumentNullException.ThrowIfNull(rawJourney);

        if (rawJourney["trfRes"]?["fareSetL"] is not JsonArray fareSets)
        {
            return;
        }

        JsonArray tickets = new();

        foreach (JsonObject fareSet in fareSets.OfType<JsonObject>())
        {
            if (fareSet["fareL"] is not JsonArray fares || fares.Count == 0)
            {
                continue;
            }

            JsonArray parsedFares = new();

            foreach (JsonObject fare in fares.OfType<JsonObject>())
            {
                parsedFares.Add(new JsonObject {["name"] = fare["name"]?.DeepClone(), ["price"] = fare["price"]?.DeepClone()});
            }

            tickets.Add(new JsonObject
            {
                ["name"] = fareSet["name"]?.DeepClone(),
                ["description"] = fareSet["desc"]?.DeepClone(),
                ["tickets"] = parsedFares
            });
        }

        parsedJourney["tickets"] = tickets;
    }
}