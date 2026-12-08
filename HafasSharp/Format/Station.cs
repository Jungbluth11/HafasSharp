using System.Text.Json.Nodes;

namespace HafasSharp.Format;

/// <summary>Formats a station ID as an mgate station location.</summary>
public static class Station
{
    /// <summary>Formats a station ID as an mgate station location.</summary>
    /// <param name="id">The provider's location identifier.</param>
    /// <returns>The formatted mgate location.</returns>
    public static JsonObject Format(string id)
    {
        return new() {["type"] = "S", ["lid"] = LocationIdentifier.Format([new("A", "1"), new("L", id)])};
    }
}