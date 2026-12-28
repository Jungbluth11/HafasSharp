using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Format;

/// <summary>Formats a station ID as an mgate station location.</summary>
public static class Station
{
    /// <summary>Returns the built-in RequestLocation model for this operation.</summary>
    public static RequestLocation Format(string id, ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatJson(id);

        return result.Deserialize<RequestLocation>(StructResult.Options);
    }

    /// <summary>Formats a station ID as an mgate station location.</summary>
    /// <param name="id">The provider's location identifier.</param>
    /// <returns>The formatted mgate location.</returns>
    public static JsonObject FormatJson(string id)
    {
        return new() {["type"] = "S", ["lid"] = LocationIdentifier.Format([new("A", "1"), new("L", id)])};
    }
}