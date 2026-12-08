namespace HafasSharp.P.Insa;

/// <summary>Provides the transport products defined by the <c>insa</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>insa</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("insa").Products;
}