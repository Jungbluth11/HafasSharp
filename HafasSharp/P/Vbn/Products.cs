namespace HafasSharp.P.Vbn;

/// <summary>Provides the transport products defined by the <c>vbn</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>vbn</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("vbn").Products;
}