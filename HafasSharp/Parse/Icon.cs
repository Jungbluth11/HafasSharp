using System.Text.Json.Nodes;

namespace HafasSharp.Parse;

/// <summary>Extracts an icon's resource type, title, and optional colors.</summary>
public static class Icon
{
    /// <summary>Extracts an icon's resource type, title, and optional colors.</summary>
    /// <param name="raw">The provider icon record, if present.</param>
    /// <returns>The parsed icon, or <see langword="null"/> for missing and empty icons.</returns>
    public static JsonObject? Parse(JsonObject? raw)
    {
        if (raw is null || raw["res"]?.ToString() == "Empty")
        {
            return null;
        }

        JsonObject result = new()
        {
            ["type"] = FirstTruthy(raw["res"]), ["title"] = FirstTruthy(raw["text"], raw["txt"], raw["txtS"])
        };

        if (JsonTruthiness.IsTruthy(raw["fg"]))
        {
            result["fgColor"] = raw["fg"]?.DeepClone();
        }

        if (JsonTruthiness.IsTruthy(raw["bg"]))
        {
            result["bgColor"] = raw["bg"]?.DeepClone();
        }

        return result;
    }

    private static JsonNode? FirstTruthy(params JsonNode?[] values)
    {
        return values.FirstOrDefault(JsonTruthiness.IsTruthy)?.DeepClone();
    }
}