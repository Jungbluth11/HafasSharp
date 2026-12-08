using System.Text.Json.Nodes;
using HafasSharp.P.Bvg;

namespace HafasSharp.P;

/// <summary>Applies provider-specific normalization to vehicle movements.</summary>
public static class MovementParsing
{
    /// <summary>Applies the selected provider's adjustments to a parsed movement in place.</summary>
    /// <param name="providerName">The provider profile identifier, if known.</param>
    /// <param name="movement">The parsed movement to update.</param>
    public static void Apply(string? providerName, JsonObject movement)
    {
        ArgumentNullException.ThrowIfNull(movement);

        switch (providerName)
        {
            case "bvg":
                if (movement["nextStopovers"] is JsonArray bvgStopovers)
                {
                    foreach (JsonObject stopover in bvgStopovers.OfType<JsonObject>())
                    {
                        Parsing.AddStopOccupancy(stopover);
                    }
                }

                break;
            case "nahsh":
                FilterStopovers(movement,
                    stop => stop["stop"] is not null || stop["arrival"] is not null || stop["departure"] is not null);

                break;
            case "saarfahrplan":
                FilterStopovers(movement, stop => stop["stop"] is not null);

                break;
            case "oebb":
                FilterStopovers(movement, stop =>
                {
                    JsonObject? location = stop["stop"] as JsonObject;

                    if (location?["station"] is JsonObject station)
                    {
                        location = station;
                    }

                    return location?["type"]?.ToString() is "stop" or "station";
                });

                if (movement["frames"] is JsonArray frames)
                {
                    JsonArray filtered = new();

                    foreach (JsonObject frame in frames.OfType<JsonObject>())
                    {
                        if (frame["origin"]?["type"]?.ToString() != "location" &&
                            frame["destination"]?["type"]?.ToString() != "location")
                        {
                            filtered.Add(frame.DeepClone());
                        }
                    }

                    movement["frames"] = filtered;
                }

                break;
        }
    }

    private static void FilterStopovers(JsonObject movement, Func<JsonObject, bool> predicate)
    {
        if (movement["nextStopovers"] is not JsonArray stopovers)
        {
            return;
        }

        JsonArray filtered = new();

        foreach (JsonObject stopover in stopovers.OfType<JsonObject>())
        {
            if (predicate(stopover))
            {
                filtered.Add(stopover.DeepClone());
            }
        }

        movement["nextStopovers"] = filtered;
    }
}