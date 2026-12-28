using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Format;

/// <summary>Formats a point of interest with coordinates as an mgate location.</summary>
public static class Poi
{
    /// <summary>Returns the built-in RequestLocation model for this operation.</summary>
    public static RequestLocation Format(string id, string name, double latitude, double longitude,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatJson(id, name, latitude, longitude);

        return result.Deserialize<RequestLocation>(StructResult.Options);
    }

    /// <summary>Formats a point of interest with coordinates as an mgate location.</summary>
    /// <param name="id">The provider's location identifier.</param>
    /// <param name="name">The display name of the point of interest.</param>
    /// <param name="latitude">The latitude in decimal degrees.</param>
    /// <param name="longitude">The longitude in decimal degrees.</param>
    /// <returns>The formatted mgate location.</returns>
    public static JsonObject FormatJson(string id, string name, double latitude, double longitude)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Address.ValidateCoordinates(latitude, longitude);

        string lid = LocationIdentifier.Format([
            new("A", "4"), new("O", name), new("L", id),
            new("X", Coord.Format(longitude).ToString()), new("Y", Coord.Format(latitude).ToString())
        ]);

        return new() {["type"] = "P", ["name"] = name, ["lid"] = lid};
    }
}