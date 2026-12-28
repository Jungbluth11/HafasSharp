using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Format;

/// <summary>Creates mgate journey filters for bicycle carriage and accessibility.</summary>
public static class Filters
{
    /// <summary>Gets a new inclusion filter for bicycle carriage.</summary>
    public static JsonObject Bike => new() {["type"] = "BC", ["mode"] = "INC"};

    /// <summary>Returns the built-in <c>RequestFilter</c> model for this operation.</summary>
    public static RequestFilter? Accessibility(string level, ResultFormat format = ResultFormat.Struct)
    {
        JsonNode? result = AccessibilityJson(level);

        return result?.Deserialize<RequestFilter>(StructResult.Options);
    }

    /// <summary>Creates an mgate filter for an accessibility level.</summary>
    /// <param name="level">The level (<c>none</c>, <c>partial</c>, or <c>complete</c>).</param>
    /// <returns>The formatted filter, or <see langword="null" /> for an unknown level.</returns>
    public static JsonObject? AccessibilityJson(string level)
    {
        return level switch
        {
            "none" => new() {["type"] = "META", ["mode"] = "INC", ["meta"] = "notBarrierfree"},
            "partial" => new() {["type"] = "META", ["mode"] = "INC", ["meta"] = "limitedBarrierfree"},
            "complete" => new() {["type"] = "META", ["mode"] = "INC", ["meta"] = "completeBarrierfree"},
            _ => null
        };
    }
}