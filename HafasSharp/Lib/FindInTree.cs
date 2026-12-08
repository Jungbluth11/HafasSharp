using System.Text.Json.Nodes;

namespace HafasSharp.Lib;

/// <summary>Finds named properties within a JSON tree.</summary>
public static class FindInTree
{
    /// <summary>Traverses objects and arrays to find occurrences of a property.</summary>
    /// <param name="root">The tree to search, or <see langword="null"/> for an empty search.</param>
    /// <param name="propertyName">The case-sensitive property name.</param>
    /// <returns>Matching values paired with their containing objects.</returns>
    public static IReadOnlyList<(JsonNode? Value, JsonObject Parent)> Find(JsonNode? root, string propertyName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);
        List<(JsonNode?, JsonObject)> matches = new();
        Visit(root, propertyName, matches);

        return matches;
    }

    private static void Visit(JsonNode? node, string propertyName, List<(JsonNode?, JsonObject)> matches)
    {
        if (node is JsonObject obj)
        {
            foreach (KeyValuePair<string, JsonNode?> property in obj.ToArray())
            {
                if (property.Key == propertyName)
                {
                    matches.Add((property.Value, obj));
                }

                Visit(property.Value, propertyName, matches);
            }
        }
        else if (node is JsonArray array)
        {
            foreach (JsonNode? child in array)
            {
                Visit(child, propertyName, matches);
            }
        }
    }
}