namespace HafasSharp.P.IrishRail;

/// <summary>Provides the transport products defined by the <c>irish-rail</c> profile.</summary>
public static class Products
{
    /// <summary>Gets the product definitions for <c>irish-rail</c>.</summary>
    public static IReadOnlyList<HafasProduct> All => ProviderProfiles.Create("irish-rail").Products;
}