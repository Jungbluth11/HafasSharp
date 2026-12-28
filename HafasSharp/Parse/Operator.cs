using System.Text.Json;
using System.Text.Json.Nodes;

namespace HafasSharp.Parse;

/// <summary>Parses a named transport operator and derives its ID.</summary>
public static class Operator
{
    /// <summary>Returns the built-in <c>Models.Operator</c> model for this operation.</summary>
    public static Models.Operator? Parse(JsonObject? raw, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result = ParseJson(raw);

        return result?.Deserialize<Models.Operator>(StructResult.Options);
    }

    /// <summary>Parses a named transport operator and derives its ID.</summary>
    /// <param name="raw">The provider operator record, if present.</param>
    /// <returns>The parsed operator, or <see langword="null" /> when no name is available.</returns>
    public static JsonObject? ParseJson(JsonObject? raw)
    {
        string? name = raw?["name"]?.ToString()?.Trim();

        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        return new() {["type"] = "operator", ["id"] = Slug(name), ["name"] = name};
    }

    private static string Slug(string value)
    {
        char[] characters = value.ToLowerInvariant().Select(character => char.IsLetterOrDigit(character) ? character : '-')
            .ToArray();

        return string.Join('-', new string(characters).Split('-', StringSplitOptions.RemoveEmptyEntries));
    }
}