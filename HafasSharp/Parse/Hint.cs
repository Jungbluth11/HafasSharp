using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Parse;

/// <summary>Normalizes a HAFAS hint or status record.</summary>
public static class Hint
{
    /// <summary>Returns the built-in <c>Models.Remark</c> model for this operation.</summary>
    public static Remark? Parse(JsonObject raw, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result = ParseJson(raw);

        return result?.Deserialize<Remark>(StructResult.Options);
    }

    /// <summary>Normalizes a HAFAS hint or status record.</summary>
    /// <param name="raw">The provider hint record.</param>
    /// <returns>The parsed hint, or <see langword="null" /> for unsupported types.</returns>
    public static JsonObject? ParseJson(JsonObject raw)
    {
        ArgumentNullException.ThrowIfNull(raw);
        string? type = raw["type"]?.ToString();
        string? code = raw["code"]?.ToString();
        string text = raw["txtN"]?.ToString()?.Trim() ?? "";
        string? iconType = raw["icon"]?["type"]?.ToString();

        if (string.IsNullOrEmpty(code))
        {
            code = iconType switch {"cancel" => "cancelled", "himWarn" => "disturbance", _ => null};
        }

        if (type == "I" && !string.IsNullOrEmpty(code) && JsonTruthiness.IsTruthy(raw["txtN"]))
        {
            string? linkType = code switch {"BB" => "stop-website", "IF" => "stop-dhid", "OZ" => "transit-authority", _ => null};

            if (linkType is not null)
            {
                return new() {["type"] = linkType, ["text"] = text == "NULL" ? null : text};
            }

            if (code == "TW" && raw["txtN"]?.ToString() is {Length: > 0} zone && zone[0] == '$')
            {
                return new() {["type"] = "local-fare-zone", ["text"] = zone[1..]};
            }

            if (code == "TW" && raw["txtN"]?.ToString() is {Length: > 0} id && id[0] == '#')
            {
                return new() {["type"] = "foreign-id", ["text"] = id[1..]};
            }
        }

        if (type == "M")
        {
            return new()
            {
                ["type"] = "status", ["summary"] = raw["txtS"]?.ToString()?.Trim() ?? "", ["code"] = code, ["text"] = text
            };
        }

        if (type == "L")
        {
            return new()
            {
                ["type"] = "status", ["code"] = "alternative-trip", ["text"] = text, ["tripId"] = raw["jid"]?.DeepClone()
            };
        }

        if (type is "A" or "I")
        {
            return new() {["type"] = "hint", ["code"] = code, ["text"] = text};
        }

        if (type is "D" or "U" or "R" or "N" or "Y" or "Q" or "P")
        {
            return new() {["type"] = "status", ["code"] = code, ["text"] = text};
        }

        return null;
    }
}