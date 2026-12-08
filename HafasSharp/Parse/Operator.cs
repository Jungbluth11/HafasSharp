using System.Text.Json.Nodes;

namespace HafasSharp.Parse;

/// <summary>Parses a named transport operator and derives its ID.</summary>
public static class Operator
{
    /// <summary>Parses a named transport operator and derives its ID.</summary>
    /// <param name="raw">The provider operator record, if present.</param>
    /// <returns>The parsed operator, or <see langword="null"/> when no name is available.</returns>
    public static JsonObject? Parse(JsonObject? raw)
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