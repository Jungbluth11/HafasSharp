using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HafasSharp.Parse;

/// <summary>Decodes route geometry and optional references to locations.</summary>
public static class Polyline
{
    /// <summary>Decodes a Google encoded polyline.</summary>
    /// <param name="encoded">The encoded coordinates.</param>
    /// <returns>The points in their original order, as latitude and longitude pairs in decimal degrees.</returns>
    public static (double Latitude, double Longitude)[] Decode(string encoded)
    {
        ArgumentNullException.ThrowIfNull(encoded);
        List<(double Latitude, double Longitude)> points = new();
        int index = 0;
        int latitude = 0;
        int longitude = 0;

        while (index < encoded.Length)
        {
            latitude += DecodeValue(encoded, ref index);
            longitude += DecodeValue(encoded, ref index);
            points.Add((latitude / 100_000d, longitude / 100_000d));
        }

        return points.ToArray();
    }

    /// <summary>Returns the built-in <c>Models.Polyline</c> model for this operation.</summary>
    public static Models.Polyline? Parse(string? encoded, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result = ParseJson(encoded);

        return result?.Deserialize<Models.Polyline>(StructResult.Options);
    }

    /// <summary>Returns the built-in <c>Models.Polyline</c> model for this operation.</summary>
    public static Models.Polyline? Parse(JsonObject raw, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result = ParseJson(raw);

        return result?.Deserialize<Models.Polyline>(StructResult.Options);
    }

    /// <summary>Parses a polyline into a GeoJSON collection of point features.</summary>
    /// <param name="encoded">The encoded coordinates, if present.</param>
    /// <returns>The GeoJSON <c>FeatureCollection</c>, or <see langword="null" /> when no points are available.</returns>
    public static JsonObject? ParseJson(string? encoded)
    {
        if (string.IsNullOrEmpty(encoded))
        {
            return null;
        }

        IReadOnlyList<(double Latitude, double Longitude)> points = Decode(encoded);

        if (points.Count == 0)
        {
            return null;
        }

        JsonArray features = new();

        foreach ((double latitude, double longitude) in points)
        {
            features.Add(new JsonObject
            {
                ["type"] = "Feature",
                ["properties"] = new JsonObject(),
                ["geometry"] = new JsonObject {["type"] = "Point", ["coordinates"] = new JsonArray(longitude, latitude)}
            });
        }

        return new() {["type"] = "FeatureCollection", ["features"] = features};
    }

    /// <summary>Parses a polyline into a GeoJSON collection of point features.</summary>
    /// <param name="raw">The raw mgate polyline object with optional resolved location references.</param>
    /// <returns>The GeoJSON <c>FeatureCollection</c>, or <see langword="null" /> when no points are available.</returns>
    public static JsonObject? ParseJson(JsonObject raw)
    {
        ArgumentNullException.ThrowIfNull(raw);
        JsonObject? featureCollection = ParseJson(raw["crdEncYX"]?.ToString());

        if (featureCollection?["features"] is not JsonArray features || raw["ppLocRefL"] is not JsonArray refs)
        {
            return featureCollection;
        }

        foreach (JsonObject reference in refs.OfType<JsonObject>())
        {
            if (!int.TryParse(reference["ppIdx"]?.ToString(), out int pointIndex) ||
                pointIndex < 0 || pointIndex >= features.Count || features[pointIndex] is not JsonObject feature ||
                reference["location"] is not JsonObject location)
            {
                continue;
            }

            feature["properties"] = location.DeepClone();
        }

        for (int index = 1; index < features.Count;)
        {
            if (features[index - 1] is not JsonObject previous || features[index] is not JsonObject current ||
                previous["geometry"]?["coordinates"] is not JsonArray previousCoordinates ||
                current["geometry"]?["coordinates"] is not JsonArray currentCoordinates ||
                previousCoordinates.Count < 2 || currentCoordinates.Count < 2 ||
                !TryDouble(previousCoordinates[0], out double previousLongitude) ||
                !TryDouble(previousCoordinates[1], out double previousLatitude) ||
                !TryDouble(currentCoordinates[0], out double currentLongitude) ||
                !TryDouble(currentCoordinates[1], out double currentLatitude) ||
                DistanceKilometers(previousLatitude, previousLongitude, currentLatitude, currentLongitude) >= 0.005)
            {
                index++;

                continue;
            }

            bool previousHasProperties = ((previous["properties"] as JsonObject)?.Count ?? 0) > 0;
            bool currentHasProperties = ((current["properties"] as JsonObject)?.Count ?? 0) > 0;

            if (!previousHasProperties && currentHasProperties)
            {
                features.RemoveAt(index - 1);
            }
            else if (!currentHasProperties && previousHasProperties)
            {
                features.RemoveAt(index);
            }
            else
            {
                index++;
            }
        }

        return featureCollection;
    }

    private static int DecodeValue(string encoded, ref int index)
    {
        int result = 0;
        int shift = 0;
        int chunk;

        do
        {
            if (index >= encoded.Length)
            {
                throw new FormatException("Invalid encoded polyline.");
            }

            chunk = encoded[index++] - 63;

            if (chunk is < 0 or > 63 || shift > 30)
            {
                throw new FormatException("Invalid encoded polyline.");
            }

            result |= (chunk & 0x1f) << shift;
            shift += 5;
        }
        while (chunk >= 0x20);

        return (result & 1) != 0 ? ~(result >> 1) : result >> 1;
    }

    private static double DegreesToRadians(double value)
    {
        return value * (Math.PI / 180d);
    }

    private static double DistanceKilometers(double latitude1, double longitude1, double latitude2, double longitude2)
    {
        const double earthRadiusKilometers = 6371.0088;
        double latitudeDelta = DegreesToRadians(latitude2 - latitude1);
        double longitudeDelta = DegreesToRadians(longitude2 - longitude1);

        double a = Math.Pow(Math.Sin(latitudeDelta / 2), 2) +
                   Math.Cos(DegreesToRadians(latitude1)) * Math.Cos(DegreesToRadians(latitude2)) *
                   Math.Pow(Math.Sin(longitudeDelta / 2), 2);

        return earthRadiusKilometers * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static bool TryDouble(JsonNode? value, out double result)
    {
        return double.TryParse(value?.ToString(), NumberStyles.Float,
            CultureInfo.InvariantCulture, out result);
    }
}