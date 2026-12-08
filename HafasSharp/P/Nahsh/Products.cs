namespace HafasSharp.P.Nahsh;

/// <summary>Provides the transport products defined by the <c>nahsh</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>nahsh</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("nahsh").Products;
}