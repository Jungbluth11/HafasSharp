using System.Text.Json.Nodes;

namespace HafasSharp.P.Pkp;

/// <summary>Normalizes PKP locations.</summary>
public static class Parsing
{
    /// <summary>Trims surrounding hyphens from PKP location names in place.</summary>
    /// <param name="parsedLocation">The parsed location to update.</param>
    public static void FixLocation(JsonObject parsedLocation)
    {
        ArgumentNullException.ThrowIfNull(parsedLocation);

        if (parsedLocation["type"]?.ToString() is not ("station" or "stop") || parsedLocation["name"]?.ToString() is not { } name)
        {
            return;
        }

        if (name.StartsWith("-", StringComparison.Ordinal))
        {
            name = name[1..];
        }

        if (name.EndsWith("-", StringComparison.Ordinal))
        {
            name = name[..^1];
        }

        parsedLocation["name"] = name;
    }
}