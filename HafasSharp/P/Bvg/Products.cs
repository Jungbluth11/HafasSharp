namespace HafasSharp.P.Bvg;

/// <summary>Provides the transport products defined by the <c>bvg</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>bvg</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("bvg").Products;
}