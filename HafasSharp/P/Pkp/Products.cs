namespace HafasSharp.P.Pkp;

/// <summary>Provides the transport products defined by the <c>pkp</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>pkp</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("pkp").Products;
}