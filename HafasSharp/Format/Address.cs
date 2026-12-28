using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Format;

/// <summary>Formats a street address with coordinates as an mgate location.</summary>
public static class Address
{
    /// <summary>Returns the built-in RequestLocation model for this operation.</summary>
    public static RequestLocation Format(string address, double latitude, double longitude, string? id = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatJson(address, latitude, longitude, id);

        return result.Deserialize<RequestLocation>(StructResult.Options);
    }

    /// <summary>Formats a street address with coordinates as an mgate location.</summary>
    /// <param name="address">The street address to send.</param>
    /// <param name="latitude">The latitude in decimal degrees.</param>
    /// <param name="longitude">The longitude in decimal degrees.</param>
    /// <param name="id">The provider's location identifier.</param>
    /// <returns>The formatted mgate location.</returns>
    public static JsonObject FormatJson(string address, double latitude, double longitude, string? id = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        ValidateCoordinates(latitude, longitude);

        List<KeyValuePair<string, string>> fields = new()
        {
            new("A", "2"),
            new("O", address),
            new("X", Coord.Format(longitude).ToString()),
            new("Y", Coord.Format(latitude).ToString())
        };

        if (!string.IsNullOrEmpty(id))
        {
            fields.Add(new("L", id));
        }

        return new() {["type"] = "A", ["name"] = address, ["lid"] = LocationIdentifier.Format(fields)};
    }

    internal static void ValidateCoordinates(double latitude, double longitude)
    {
        if (!double.IsFinite(latitude) || latitude is < -90 or > 90)
        {
            throw new ArgumentOutOfRangeException(nameof(latitude));
        }

        if (!double.IsFinite(longitude) || longitude is < -180 or > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(longitude));
        }
    }
}