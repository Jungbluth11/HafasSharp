using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace HafasSharp.P.Db;

/// <summary>Enriches parsed DB locations with provider metadata.</summary>
public static class LocationParsing
{
    private static readonly IReadOnlyDictionary<string, string> FacilityNames =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["3-s-zentrale"] = "3SZentrale",
            ["parkplatze"] = "parkingLots",
            ["fahrrad-stellplatze"] = "bicycleParkingRacks",
            ["opnv-anbindung"] = "localPublicTransport",
            ["wc"] = "toilets",
            ["schliessfacher"] = "lockers",
            ["reisebedarf"] = "travelShop",
            ["stufenfreier-zugang"] = "stepFreeAccess",
            ["ein-umsteigehilfe"] = "boardingAid",
            ["taxi-am-bahnhof"] = "taxis"
        };

    /// <summary>Adds DB-specific details to a parsed location in place.</summary>
    /// <param name="parsedLocation">The parsed location to update.</param>
    /// <param name="rawLocation">The raw provider location record.</param>
    public static void AddDetails(JsonObject parsedLocation, JsonObject rawLocation)
    {
        ArgumentNullException.ThrowIfNull(parsedLocation);
        ArgumentNullException.ThrowIfNull(rawLocation);

        if (parsedLocation["type"]?.ToString() is not ("station" or "stop") || rawLocation["gridL"] is not JsonArray rawGrids)
        {
            return;
        }

        Grid[] grids = rawGrids.OfType<JsonObject>().Select(ParseGrid).ToArray();
        Grid? facilities = grids.FirstOrDefault(grid => Slug(grid.Title) == "ausstattung");

        if (facilities is not null)
        {
            JsonObject parsedFacilities = new();
            HashSet<(string Key, string Value)> seen = new();

            foreach (string[] row in facilities.Rows)
            {
                if (row.Length < 2)
                {
                    continue;
                }

                string slug = Slug(row[0]);

                if (!FacilityNames.TryGetValue(slug, out string? property) || !seen.Add((row[0], row[1])))
                {
                    continue;
                }

                string value = row[1].ToLowerInvariant();

                parsedFacilities[property] = value switch
                {
                    "ja" => JsonValue.Create(true),
                    "nein" => JsonValue.Create(false),
                    _ => JsonValue.Create(value)
                };
            }

            parsedLocation["facilities"] = parsedFacilities;
        }

        Grid? openingHours = grids.FirstOrDefault(grid => Slug(grid.Title) == "offnungszeiten-reisezentrum");

        if (openingHours is not null)
        {
            JsonObject hours = new();

            foreach (string[] row in openingHours.Rows)
            {
                if (row.Length >= 2 && !string.IsNullOrWhiteSpace(row[0]))
                {
                    hours[row[0]] = row[1];
                }
            }

            hours["raw"] = FormatRows(openingHours.Rows);
            parsedLocation["reisezentrumOpeningHours"] = hours;
        }

        JsonArray otherGrids = new();

        foreach (Grid grid in grids)
        {
            string slug = Slug(grid.Title);

            if (slug is "ausstattung" or "offnungszeiten-reisezentrum")
            {
                continue;
            }

            otherGrids.Add(new JsonObject {["title"] = grid.Title, ["rows"] = FormatRows(grid.Rows)});
        }

        if (otherGrids.Count > 0)
        {
            parsedLocation["grids"] = otherGrids;
        }
    }

    private static JsonArray FormatRows(IEnumerable<string[]> rows)
    {
        return new(rows.Select(row =>
            (JsonNode?)new JsonArray(row.Select(value => (JsonNode?)JsonValue.Create(value)).ToArray())).ToArray());
    }

    private static Grid ParseGrid(JsonObject raw)
    {
        string title = raw["title"]?.ToString() ?? "";
        int columns = int.TryParse(raw["nCols"]?.ToString(), out int parsedColumns) ? parsedColumns : 0;

        if (columns <= 0 || raw["itemL"] is not JsonArray items)
        {
            return new(title, Array.Empty<string[]>());
        }

        string[] cells = items.Select(ReadCell).ToArray();
        List<string[]> rows = new();

        for (int index = 0; index < cells.Length; index += columns)
        {
            rows.Add(cells.Skip(index).Take(columns).ToArray());
        }

        return new(title, rows);
    }

    private static string ReadCell(JsonNode? item)
    {
        if (item is not JsonObject cell)
        {
            return "";
        }

        JsonNode? hint = cell["hints"] is JsonArray hints && hints.Count > 0 ? hints[0]
            : cell["remarkRefs"] is JsonArray references && references.Count > 0 ? references[0]?["hint"] : null;

        return hint?["text"]?.ToString() ?? hint?["txtN"]?.ToString() ?? cell["text"]?.ToString() ?? "";
    }

    private static string Slug(string value)
    {
        string decomposed = value.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        StringBuilder builder = new(decomposed.Length);
        bool separatorPending = false;

        foreach (char character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                if (separatorPending && builder.Length > 0)
                {
                    builder.Append('-');
                }

                builder.Append(character);
                separatorPending = false;
            }
            else
            {
                separatorPending = true;
            }
        }

        return builder.ToString();
    }

    private sealed record Grid(string Title, IReadOnlyList<string[]> Rows);
}