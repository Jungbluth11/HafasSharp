using System.Text.Json.Nodes;

namespace HafasSharp.P.Vbb;

/// <summary>Extracts VBB stop identifiers.</summary>
public static class ParseLocDhid
{
    private const string DhidPrefix = "A×";

    /// <summary>Adds the DHID from the raw location to the parsed location when available.</summary>
    /// <param name="location">The parsed location containing numeric <c>latitude</c> and <c>longitude</c>.</param>
    /// <param name="rawLocation">The raw provider location record.</param>
    public static void ParseAndAddLocationDhid(JsonObject location, JsonObject rawLocation)
    {
        ArgumentNullException.ThrowIfNull(location);
        ArgumentNullException.ThrowIfNull(rawLocation);

        if (rawLocation["gidL"] is not JsonArray gids)
        {
            return;
        }

        string? dhid = gids.OfType<JsonValue>()
            .Select(gid => gid.ToString())
            .FirstOrDefault(gid => gid.StartsWith(DhidPrefix, StringComparison.Ordinal));

        if (dhid is not null)
        {
            location["stationDHID"] = dhid[DhidPrefix.Length..];
        }
    }
}