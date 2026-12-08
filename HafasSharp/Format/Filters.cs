using System.Text.Json.Nodes;

namespace HafasSharp.Format;

/// <summary>Creates mgate journey filters for bicycle carriage and accessibility.</summary>
public static class Filters
{
    /// <summary>Gets a new inclusion filter for bicycle carriage.</summary>
    public static JsonObject Bike => new() {["type"] = "BC", ["mode"] = "INC"};

    /// <summary>Creates an mgate filter for an accessibility level.</summary>
    /// <param name="level">The level (<c>none</c>, <c>partial</c>, or <c>complete</c>).</param>
    /// <returns>The formatted filter, or <see langword="null"/> for an unknown level.</returns>
    public static JsonObject? Accessibility(string level)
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