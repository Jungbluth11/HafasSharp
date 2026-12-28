using System.Text.Json;
using System.Text.Json.Nodes;
using HafasSharp.Models;

namespace HafasSharp.Format;

/// <summary>Encodes the selected provider products as an mgate <c>PROD</c> inclusion filter.</summary>
public static class ProductsFilter
{
    /// <summary>Returns the built-in RequestFilter model for this operation.</summary>
    public static RequestFilter Format(HafasProfile profile, IReadOnlyDictionary<string, bool>? selection = null,
        ResultFormat format = ResultFormat.Struct)
    {
        JsonObject result = FormatJson(profile, selection);

        return result.Deserialize<RequestFilter>(StructResult.Options);
    }

    /// <summary>Encodes the selected provider products as an mgate <c>PROD</c> inclusion filter.</summary>
    /// <param name="profile">The provider profile.</param>
    /// <param name="selection">Overrides keyed by product ID. Entries omitted from the dictionary use the profile defaults.</param>
    /// <returns>The mgate filter object with the selected product mask.</returns>
    public static JsonObject FormatJson(HafasProfile profile, IReadOnlyDictionary<string, bool>? selection = null)
    {
        return RequestFormatting.FormatProductsFilterJson(profile, selection);
    }
}