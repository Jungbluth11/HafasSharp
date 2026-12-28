using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Format;

/// <summary>Converts a station ID or a parsed location into mgate location format.</summary>
public static class Location
{
    /// <summary>Returns the built-in RequestLocation model for this operation.</summary>
    public static RequestLocation Format(string stationId, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatJson(stationId);

        return result.Deserialize<RequestLocation>(StructResult.Options);
    }

    /// <summary>Returns the built-in RequestLocation model for this operation.</summary>
    public static RequestLocation Format(JsonObject location, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatJson(location);

        return result.Deserialize<RequestLocation>(StructResult.Options);
    }

    /// <summary>Formats a station ID as an mgate location.</summary>
    /// <param name="stationId">The provider's station or stop ID.</param>
    /// <returns>The formatted mgate location.</returns>
    public static JsonObject FormatJson(string stationId)
    {
        return Station.FormatJson(stationId);
    }

    /// <summary>Formats a parsed station, stop, address, or point of interest as an mgate location.</summary>
    /// <param name="location">The parsed location to convert.</param>
    /// <returns>The formatted mgate location.</returns>
    public static JsonObject FormatJson(JsonObject location)
    {
        ArgumentNullException.ThrowIfNull(location);
        string? type = location["type"]?.ToString();

        if (type is "station" or "stop")
        {
            return Station.FormatJson(RequiredString(location, "id"));
        }

        double latitude = RequiredDouble(location, "latitude");
        double longitude = RequiredDouble(location, "longitude");

        if (location["poi"]?.ToString() == "true")
        {
            return Poi.FormatJson(RequiredString(location, "id"), RequiredString(location, "name"), latitude, longitude);
        }

        if (location["address"] is JsonNode address)
        {
            return Address.FormatJson(address.ToString(), latitude, longitude, location["id"]?.ToString());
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