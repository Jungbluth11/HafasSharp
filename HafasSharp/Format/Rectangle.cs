using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Format;

/// <summary>Formats a bounding box as lower-left and upper-right mgate coordinates.</summary>
public static class Rectangle
{
    /// <summary>Returns the built-in BoundingRectangle model for this operation.</summary>
    public static BoundingRectangle Format(double north, double west, double south, double east,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatJson(north, west, south, east);

        return result.Deserialize<BoundingRectangle>(StructResult.Options);
    }

    /// <summary>Formats a bounding box as lower-left and upper-right mgate coordinates.</summary>
    /// <param name="north">The northern latitude in decimal degrees.</param>
    /// <param name="west">The western longitude in decimal degrees.</param>
    /// <param name="south">The southern latitude in decimal degrees.</param>
    /// <param name="east">The eastern longitude in decimal degrees.</param>
    /// <returns>An mgate object with <c>llCrd</c> and <c>urCrd</c> corners.</returns>
    public static JsonObject FormatJson(double north, double west, double south, double east)
    {
        return new()
        {
            ["llCrd"] = new JsonObject {["x"] = Coord.Format(west), ["y"] = Coord.Format(south)},
            ["urCrd"] = new JsonObject {["x"] = Coord.Format(east), ["y"] = Coord.Format(north)}
        };
    }
}