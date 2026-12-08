using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HafasSharp.P.Db;

/// <summary>Interprets DB fare and occupancy data.</summary>
public static class JourneyParsing
{
    /// <summary>Adds fare and occupancy details from a DB connection record in place.</summary>
    /// <param name="parsedJourney">The parsed journey to update.</param>
    /// <param name="rawJourney">The raw provider journey record.</param>
    /// <param name="requestedFirstClass">Whether the request asks for first-class travel.</param>
    public static void AddFareDetails(JsonObject parsedJourney, JsonObject rawJourney, bool requestedFirstClass = false)
    {
        ArgumentNullException.ThrowIfNull(parsedJourney);
        ArgumentNullException.ThrowIfNull(rawJourney);
        parsedJourney["price"] = null;

        if (rawJourney["trfRes"]?["fareSetL"] is not JsonArray fareSets)
        {
            return;
        }

        if (fareSets.Count > 0 && fareSets[0]?["fareL"] is JsonArray firstFares && firstFares.Count > 0 &&
            firstFares[0] is JsonObject firstFare &&
            TryAmount(firstFare["price"]?["amount"], out decimal amount) && amount >= 0)
        {
            parsedJourney["price"] = new JsonObject {["amount"] = amount / 100m, ["currency"] = "EUR", ["hint"] = null};
        }

        JsonArray tickets = new();

        foreach (JsonObject fareSet in fareSets.OfType<JsonObject>())
        {
            if (fareSet["fareL"] is not JsonArray fares || fares.Count == 0 || fares[0] is not JsonObject fare)
            {
                continue;
            }

            if (fare["ticketL"] is not JsonArray ticketList || ticketList.Count == 0 ||
                ticketList[0] is not JsonObject firstTicket)
            {
                tickets.Add(new JsonObject
                {
                    ["name"] = fare["buttonText"]?.DeepClone(),
                    ["priceObj"] = new JsonObject {["amount"] = fare["price"]?["amount"]?.DeepClone()}
                });

                continue;
            }

            JsonObject ticket = new()
            {
                ["name"] = (fare["name"] ?? firstTicket["name"])?.DeepClone(),
                ["priceObj"] = firstTicket["price"]?.DeepClone(),
                ["addData"] = fareSets[0]?["addData"]?.DeepClone(),
                ["addDataTicketInfo"] = fareSet["addData"]?.DeepClone(),
                ["addDataTicketDetails"] = fare["addData"]?.DeepClone(),
                ["addDataTravelInfo"] = firstTicket["addData"]?.DeepClone(),
                ["firstClass"] = IsFirstClass(fareSet["addData"]?.ToString(), requestedFirstClass)
            };

            tickets.Add(ticket);
        }

        parsedJourney["tickets"] = tickets;

        if (tickets.Count > 0 && parsedJourney["price"] is null &&
            tickets[0]?["priceObj"] is JsonObject ticketPrice && TryAmount(ticketPrice["amount"], out decimal ticketAmount))
        {
            JsonObject price = (JsonObject)ticketPrice.DeepClone();
            price["amount"] = ticketAmount / 100m;
            price["currency"] = "EUR";
            parsedJourney["price"] = price;
        }
    }

    /// <summary>Adds links to available DB ticket offers in place.</summary>
    /// <param name="parsedJourney">The parsed journey to update.</param>
    /// <param name="options">The DB journey options.</param>
    /// <param name="language">The request language code, if supplied.</param>
    public static void AddOfferSelectionUrls(JsonObject parsedJourney, JourneyOptions options, string? language)
    {
        ArgumentNullException.ThrowIfNull(parsedJourney);
        ArgumentNullException.ThrowIfNull(options);

        if (!options.GenerateUnreliableTicketUrls || parsedJourney["tickets"] is not JsonArray tickets ||
            !tickets.OfType<JsonObject>().Any(ticket => !string.IsNullOrEmpty(ticket["addDataTicketInfo"]?.ToString())))
        {
            return;
        }

        string endpoint = language == "de" ? "dox" : "eox";
        JsonArray? legs = parsedJourney["legs"] as JsonArray;
        string originId = legs?.FirstOrDefault()?["origin"]?["id"]?.ToString() ?? "undefined";
        string departure = legs?.FirstOrDefault()?["departure"]?.ToString() ?? "undefined";
        string destinationId = legs?.LastOrDefault()?["destination"]?["id"]?.ToString() ?? "undefined";
        string refreshToken = parsedJourney["refreshToken"]?.ToString() ?? "undefined";

        foreach (JsonObject ticket in tickets.OfType<JsonObject>())
        {
            string? context = ParseOfferContext(ticket["addDataTicketInfo"]?.ToString());

            if (string.IsNullOrEmpty(context))
            {
                ticket["url"] = null;

                continue;
            }

            (string Key, string Value)[] parameters = new (string Key, string Value)[]
            {
                ("A.1", options.Age?.ToString(CultureInfo.InvariantCulture) ?? "undefined"), ("E", "F"),
                ("E.1", options.LoyaltyCardId?.ToString(CultureInfo.InvariantCulture) ?? "0"),
                ("K", options.FirstClass ? "1" : "2"), ("M", "D"), ("RT.1", "E"), ("SS", originId), ("T", departure),
                ("VH", refreshToken), ("ZS", destinationId), ("journeyOptions", "0"), ("journeyProducts", "1023"),
                ("optimize", "1"), ("returnurl", "dbnavigator://"), ("shpCtx", context)
            };

            string query = string.Join("&", parameters.Select(parameter =>
                $"{EncodeQueryValue(parameter.Key)}={EncodeQueryValue(parameter.Value)}"));

            ticket["url"] = $"https://mobile.bahn.de/bin/mobil/query.exe/{endpoint}?{query}";
        }
    }

    /// <summary>Resolves the occupancy value for the requested travel class.</summary>
    /// <param name="factors">The shared DB occupancy table.</param>
    /// <param name="indexes">The indices associated with the trip or stop.</param>
    /// <param name="firstClass">Whether to use first-class occupancy on profiles that provide class-specific data.</param>
    /// <returns>The normalized occupancy value, if available.</returns>
    public static string? ParseLoadFactor(JsonArray? factors, JsonArray? indexes, bool firstClass = false)
    {
        if (factors is null || indexes is null)
        {
            return null;
        }

        string targetClass = firstClass ? "FIRST" : "SECOND";

        foreach (JsonNode? item in indexes)
        {
            if (!int.TryParse(item?.ToString(), out int index) || index < 0 || index >= factors.Count ||
                factors[index] is not JsonObject factor || factor["c"]?.ToString() != targetClass ||
                !int.TryParse(factor["r"]?.ToString(), out int rating))
            {
                continue;
            }

            return rating switch {1 => "low-to-medium", 2 => "high", 3 => "very-high", 4 => "exceptionally-high", _ => null};
        }

        return null;
    }

    private static string EncodeQueryValue(string value)
    {
        return Uri.EscapeDataString(value)
            .Replace("~", "%7E", StringComparison.Ordinal)
            .Replace("%2A", "*", StringComparison.Ordinal)
            .Replace("%20", "+", StringComparison.Ordinal);
    }

    private static bool IsFirstClass(string? encodedData, bool requestedFirstClass)
    {
        if (string.IsNullOrEmpty(encodedData))
        {
            return false;
        }

        try
        {
            using JsonDocument json = JsonDocument.Parse(Convert.FromBase64String(encodedData));

            return json.RootElement.ValueKind != JsonValueKind.Null &&
                   (requestedFirstClass || (json.RootElement.ValueKind == JsonValueKind.Object &&
                                            json.RootElement.TryGetProperty("Upsell", out JsonElement upsell) &&
                                            upsell.ValueKind == JsonValueKind.String && upsell.GetString() == "S1"));
        }
        catch (FormatException)
        {
            return false;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string? ParseOfferContext(string? encodedData)
    {
        if (string.IsNullOrWhiteSpace(encodedData))
        {
            return null;
        }

        try
        {
            string normalized = encodedData.Replace('-', '+').Replace('_', '/');
            normalized = normalized.PadRight(normalized.Length + (4 - normalized.Length % 4) % 4, '=');
            using JsonDocument document = JsonDocument.Parse(Convert.FromBase64String(normalized));

            return document.RootElement.ValueKind == JsonValueKind.Object &&
                   document.RootElement.TryGetProperty("shpCtx", out JsonElement context) &&
                   context.ValueKind == JsonValueKind.String
                ? context.GetString()
                : null;
        }
        catch (FormatException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool TryAmount(JsonNode? value, out decimal amount)
    {
        return decimal.TryParse(value?.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out amount);
    }
}