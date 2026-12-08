using System.Text.Json.Nodes;

namespace HafasSharp.Format;

/// <summary>Encodes the selected provider products as an mgate <c>PROD</c> inclusion filter.</summary>
public static class ProductsFilter
{
    /// <summary>Encodes the selected provider products as an mgate <c>PROD</c> inclusion filter.</summary>
    /// <param name="profile">The provider profile.</param>
    /// <param name="selection">Overrides keyed by product ID. Entries omitted from the dictionary use the profile defaults.</param>
    /// <returns>The mgate filter object with the selected product mask.</returns>
    public static JsonObject Format(HafasProfile profile, IReadOnlyDictionary<string, bool>? selection = null)
    {
        return RequestFormatting.FormatProductsFilter(profile, selection);
    }
}