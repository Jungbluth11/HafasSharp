using System.Globalization;
using System.Text.Json.Nodes;

namespace HafasSharp.Format;

/// <summary>Converts a station ID or a parsed location into mgate location format.</summary>
public static class Location
{
    /// <summary>Formats a station ID as an mgate location.</summary>
    /// <param name="stationId">The provider's station or stop ID.</param>
    /// <returns>The formatted mgate location.</returns>
    public static JsonObject Format(string stationId)
    {
        return Station.Format(stationId);
    }

    /// <summary>Formats a parsed station, stop, address, or point of interest as an mgate location.</summary>
    /// <param name="location">The parsed location to convert.</param>
    /// <returns>The formatted mgate location.</returns>
    public static JsonObject Format(JsonObject location)
    {
        ArgumentNullException.ThrowIfNull(location);
        string? type = location["type"]?.ToString();

        if (type is "station" or "stop")
        {
            return Station.Format(RequiredString(location, "id"));
        }

        double latitude = RequiredDouble(location, "latitude");
        double longitude = RequiredDouble(location, "longitude");

        if (location["poi"]?.ToString() == "true")
        {
            return Poi.Format(RequiredString(location, "id"), RequiredString(location, "name"), latitude, longitude);
        }

        if (location["address"] is JsonNode address)
        {
            return Address.Format(address.ToString(), latitude, longitude, location["id"]?.ToString());
        }

        throw new ArgumentException($"Unsupported location type '{type ?? "<missing>"}'.", nameof(location));
    }

    private static double RequiredDouble(JsonObject value, string key)
    {
        return double.TryParse(value[key]?.ToString(), NumberStyles.Float,
            CultureInfo.InvariantCulture, out double number)
            ? number
            : throw new ArgumentException($"Location '{key}' must be a number.");
    }

    private static string RequiredString(JsonObject value, string key)
    {
        return !string.IsNullOrWhiteSpace(value[key]?.ToString())
            ? value[key]!.ToString()
            : throw new ArgumentException($"Location '{key}' is required.");
    }
}