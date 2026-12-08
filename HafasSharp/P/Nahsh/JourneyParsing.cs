using System.Text.Json.Nodes;
using HafasSharp.Parse;

namespace HafasSharp.P.Nahsh;

/// <summary>Parses Nahsh fare information.</summary>
public static class JourneyParsing
{
    /// <summary>Adds fare data from the raw provider journey to the parsed journey in place.</summary>
    /// <param name="parsedJourney">The parsed journey to update.</param>
    /// <param name="rawJourney">The raw provider journey record.</param>
    public static void AddTickets(JsonObject parsedJourney, JsonObject rawJourney)
    {
        ArgumentNullException.ThrowIfNull(parsedJourney);
        ArgumentNullException.ThrowIfNull(rawJourney);

        if (rawJourney["trfRes"]?["fareSetL"] is not JsonArray fareSets || fareSets.Count == 0)
        {
            return;
        }

        JsonArray tickets = new();

        foreach (JsonObject fareSet in fareSets.OfType<JsonObject>())
        {
            string? tariff = fareSet["desc"]?.ToString();

            if (string.IsNullOrEmpty(tariff) || fareSet["fareL"] is not JsonArray fares)
            {
                continue;
            }

            foreach (JsonObject fare in fares.OfType<JsonObject>())
            {
                string? variant = fare["name"]?.ToString();

                if (string.IsNullOrEmpty(variant))
                {
                    continue;
                }

                JsonObject ticket = new() {["name"] = $"{tariff} - {variant}", ["tariff"] = tariff, ["variant"] = variant};

                if (fare["prc"] is JsonValue priceValue && priceValue.TryGetValue<int>(out int price) && price != 0 &&
                    JsonTruthiness.IsTruthy(fare["cur"]))
                {
                    ticket["amount"] = price / 100m;
                    ticket["currency"] = fare["cur"]!.ToString();
                }
                else
                {
                    ticket["amount"] = null;
                    ticket["hint"] = "No pricing information available.";
                }

                tickets.Add(ticket);
            }
        }

        parsedJourney["tickets"] = tickets;
    }
}